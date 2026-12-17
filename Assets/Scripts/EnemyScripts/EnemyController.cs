using System.Collections.Generic;
using UnityEngine;

// LEGACY CODE,
// YOU DO NOT HAVE TO TOUCH THIS SCRIPT FOR A PASS

public class EnemyController : MonoBehaviour, IDamageable
{
    public struct TileContext
    {
        public TileContext(GridTile aTile) { tile = aTile; }
        public GridTile tile;
    }

    [SerializeField] RobotAnimator controller_Animator;
    [SerializeField] float controller_MovementSpeed;
    [SerializeField] GameObject Projectile;
    [SerializeField] GameObject Ragdoll;
    [SerializeField] AudioClip SFX_Hit;
    [SerializeField] AudioClip SFX_Death;

    public Dictionary<Vector2Int, TileContext> map = new Dictionary<Vector2Int, TileContext>();
    public List<Vector3> moveBuffer = new List<Vector3>();
    public List<Vector3> shootBuffer = new List<Vector3>();

    public float Health;

    const float fireRate = 0.7f;
    float nextFire = 0;
    bool isDead = false;

    Vector3 CurrentWorldPosition;
    public void InitializeController()
    {
        Director.Instance.AddEnemy(this);
        float minDist = float.MaxValue;
        controller_Animator.SetGrounded(true);
        foreach (var t in MapGrid.Instance.GetTiles())
        {
            float curDist = Vector3.Distance(transform.position, t.Value.tile_object.transform.position);
            if (curDist < minDist)
            {
                CurrentWorldPosition = t.Value.tile_object.transform.position;
                minDist = curDist;
            }
            map.Add(t.Key, new TileContext(t.Value));
        }
        transform.position = CurrentWorldPosition;
    }
    public void UpdateController()
    {
        if (shootBuffer.Count > 0)
        {
            controller_Animator.SetMovement(Vector2.zero);
            if (nextFire < 1) nextFire += Time.deltaTime * fireRate;
            if (nextFire >= 1)
            {
                Shoot(shootBuffer[0]);
                shootBuffer.RemoveAt(0);
                nextFire = 0;
            }

            return;
        }

        transform.position = Vector3.MoveTowards(transform.position, CurrentWorldPosition, controller_MovementSpeed * Time.deltaTime);

        Vector3 forward = Vector3.Scale((CurrentWorldPosition - transform.position).normalized, new Vector3(1, 0, 1));
        if (forward.magnitude > 0.1f) transform.forward = forward.normalized;

        controller_Animator.SetMovement(moveBuffer.Count == 0 ? new Vector2(0, 0) : new Vector2(0, 1));
        if (moveBuffer.Count == 0) return;

        float curDistGridPos = Vector3.Distance(transform.position, CurrentWorldPosition);
        if (curDistGridPos > 0.01f) return;

        CurrentWorldPosition = moveBuffer[0];
        moveBuffer.RemoveAt(0);
    }

    public void AddShootBuffer(Vector3 aPosition)
    {
        shootBuffer.Add(aPosition);
    }

    public void SetMoveBuffer(List<Vector2Int> somePositions)
    {
        for (int i = 0; i < somePositions.Count; i++)
        {
            if (!TryMove(somePositions[i]))
            {
                return;
            }
        }
    }
    public void AppendMoveBuffer(Vector2Int aPosition)
    {
        TryMove(aPosition);
    }
    public bool TryMove(Vector2Int aPosition)
    {
        if (!map.ContainsKey(aPosition))
        {
            Debug.LogError($"POSITION NOT ADDED TO MOVE BUFFER. POSITION NOT VALID {aPosition}");
            return false;
        }

        Vector3 from = moveBuffer.Count > 0 ? moveBuffer[moveBuffer.Count - 1] : transform.position;
        if (Vector3.Distance(from, map[aPosition].tile.tile_object.transform.position) > MapGrid.MapGridMaxDist)
        {
            Debug.LogError($"POSITION NOT ADDED TO MOVE BUFFER. POSITION TOO FAR AWAY {aPosition}");
            return false;
        }

        moveBuffer.Add(map[aPosition].tile.tile_object.transform.position);
        return true;
    }

    public Vector2Int GetPosition(Vector3 world)
    {
        Vector2Int returnValue = Vector2Int.zero;
        float minDist = float.MaxValue;
        foreach (var t in map)
        {
            float curDist = Vector3.Distance(world, t.Value.tile.tile_object.transform.position);
            if (curDist < minDist)
            {
                returnValue = t.Key;
                minDist = curDist;
            }
        }
        return returnValue;
    }
    public bool IsWalkable(Vector2Int pos) => map.ContainsKey(pos);
    public bool CanStep(Vector2Int from, Vector2Int to)
    {
        return IsWalkable(to) && Mathf.Abs(to.x - from.x) <= 1 && Mathf.Abs(to.y - from.y) <= 1;
    }
    static readonly Vector2Int[] Directions =
    {
        new Vector2Int( 1,  0), new Vector2Int(-1,  0),
        new Vector2Int( 0,  1), new Vector2Int( 0, -1),
        new Vector2Int( 1,  1), new Vector2Int( 1, -1),
        new Vector2Int(-1,  1), new Vector2Int(-1, -1),
    };
    public List<Vector2Int> GetNeighbors(Vector2Int pos)
    {
        var result = new List<Vector2Int>();

        foreach (Vector2Int dir in Directions)
        {
            Vector2Int next = pos + dir;
            if (!map.ContainsKey(next)) continue;

            bool isDiagonal = dir.x != 0 && dir.y != 0;
            if (isDiagonal &&
                (!map.ContainsKey(pos + new Vector2Int(dir.x, 0)) ||
                 !map.ContainsKey(pos + new Vector2Int(0, dir.y))))
                continue;

            result.Add(next);
        }
        return result;
    }
    private void Shoot(Vector3 aPosition)
    {
        Vector3 direction = aPosition - transform.position;
        transform.forward = direction.normalized;
        controller_Animator.SetTrigger("Shoot");

        Vector3 spawnPos = transform.position;
        spawnPos += transform.forward * 1.1f;
        spawnPos += Vector3.up * 1.1f;

        Projectile bullet = Instantiate(Projectile, spawnPos, Quaternion.identity).GetComponent<Projectile>();
        bullet.Initialize(direction.normalized * 100f, 10);
    }
    private void OnDrawGizmos()
    {
        if (moveBuffer == null) return;
        if (shootBuffer == null) return;

        if (shootBuffer.Count > 0)
        {
            float radius = 0.6f;
            Gizmos.color = Color.red;
            Gizmos.DrawWireSphere(transform.position + new Vector3(0, 5, 0), radius);
            Gizmos.color = Color.green;
            Gizmos.DrawWireSphere(transform.position + new Vector3(0, 5, 0), radius * nextFire);
        }

        Gizmos.color = Color.yellow;
        foreach (Vector3 pos in moveBuffer)
        {
            Gizmos.DrawWireSphere(pos, 0.4f);
        }
    }

    public void TakeDamage(float someDamage, Vector3 FromDirection, DamageSource aSource)
    {
        Health -= someDamage;
        SoundManager.Instance.SpawnWorldSoundFX(SFX_Hit, transform.position);
        if (Health > 0 || isDead) return;

        if(Director.Instance.HasEnemy(this)) Director.Instance.RemoveEnemy(this);    

        isDead = true;
        GameObject newRagdoll = Instantiate(Ragdoll, transform.position, Quaternion.identity);
        newRagdoll.transform.rotation = controller_Animator.transform.rotation;

        Rigidbody[] rigidBodies = newRagdoll.GetComponentsInChildren<Rigidbody>();
        Rigidbody body = rigidBodies[Random.Range(0, rigidBodies.Length)];
        body.AddForce((FromDirection * 20) + Vector3.up * 10, ForceMode.Impulse);

        SoundManager.Instance.SpawnWorldSoundFX(SFX_Death, transform.position);

        Destroy(gameObject);
        Destroy(newRagdoll, 15);
    }
}
