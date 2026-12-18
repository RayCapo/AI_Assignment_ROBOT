using System.Collections.Generic;
using System.IO;
using Unity.Jobs;
using UnityEngine;

[RequireComponent(typeof(EnemyController))]
public class EnemyBehavior : MonoBehaviour
{
    public static EnemyBehavior Instance;

    [SerializeField] ThirdPersonMovement player;
    EnemyController controller;
    public EnemySate currentState = EnemySate.Idle;
    public enum EnemySate
    {
        Idle,
        Moving,
        Shooting,
        Fleeing,
        Dying,

    }

    
    private void Awake()
    {
        player = GameObject.FindGameObjectWithTag("Player").GetComponent<ThirdPersonMovement>();


        // controller has the animations + moving + shooting
        controller = GetComponent<EnemyController>();

        if (Instance == null)
        {
            Instance = this;
        }
    }

    private void Start()
    {
        controller.InitializeController();

        // imagine get path would be replaced with "GetDjikstraPath(player.transform.position);"
        List<Vector2Int> path = GetPath(new Vector3(14, 0, -14));

        if (path.Count > 0)
        {
            // You add a list of vector2int (the tiles position in gridspace) as the walk buffer.
            // The controller will walk automatically once you add a path to it's buffer.
            controller.SetMoveBuffer(path);
        }
    }
    private void Update()
    {
        // This is required to update the controller that moves the enemy and makes it shoot.
        controller.UpdateController();

        //MoveNorth();

        // Maybe update your statemachine here? ;)
        if (controller.moveBuffer.Count == 0)
        {
            controller.SetMoveBuffer(GetPath(new Vector3(14, 0, -14)));
        }


        //switch(currentState)
        //{
        //    case EnemySate.Idle:
        //        // Handle idle state
        //        break;
        //    case EnemySate.Moving:
        //        // Handle moving state
        //        break;
        //    case EnemySate.Shooting:
        //        // Handle shooting state
        //        break;
        //    case EnemySate.Fleeing:
        //        // Handle fleeing state
        //        break;
        //    case EnemySate.Dying:
        //        // Handle dying state
        //        break;
        //}
    }

    public void MoveNorth() // The most basic way to move the controller (used only for testing)
    {
        Vector2Int myCurrent = controller.GetPosition(transform.position);
        Vector2Int moveForward = myCurrent += new Vector2Int(0, 1);
        if (controller.CanStep(myCurrent, moveForward)) controller.AppendMoveBuffer(moveForward);
    }

    public List<Vector2Int> GetPath(Vector3 thaGoal)
    {
        //create a list of vector2int to hold the path
        List<Vector2Int> path = new List<Vector2Int>(); 

        // Get the current position of the enemy in grid space
        Vector2Int start = controller.GetPosition(transform.position);
        // Get the goal position in grid space
        Vector2Int goal = controller.GetPosition(thaGoal);

        // Create a queue to hold the positions to explore
        Queue<Vector2Int> queue = new Queue<Vector2Int>();
        // Add the starting position to the queue
        queue.Enqueue(start);

        
        // HashSet is a collection that contains no duplicate elements and allows for fast lookups
        HashSet<Vector2Int> visited = new HashSet<Vector2Int>();
        visited.Add(start); // Add the starting position to the visited set

        Dictionary<Vector2Int, Vector2Int> cameFrom = new Dictionary<Vector2Int, Vector2Int>();


        // While the queue is not empty, continue exploring the positions
        while (queue.Count > 0)
        {

            // Set the current position to the position dequeued from the queue
            Vector2Int currentNode = queue.Dequeue();

            if (currentNode == goal) break; // If the current position is the goal, exit the loop

            // We go through every neighbor of the current node
            // and add it to the queue if it hasn't been visited yet
            foreach (Vector2Int neighbour in controller.GetNeighbors(currentNode))
            {
                if(!visited.Contains(neighbour))
                {
                    cameFrom[neighbour] = currentNode; // Keep track of where we came from
                    visited.Add(neighbour);
                    queue.Enqueue(neighbour); // Add the neighbour to the queue
                }
            }
        }

        if (!visited.Contains(goal)) return path;
        
        // Reconstruct the path from the goal to the start
        Vector2Int current = goal;

        while (current != start)
        {
            path.Add(current);
            current = cameFrom[current];
        }
        path.Reverse();

        Debug.Log(queue.Count);
        return path;
    }

    //public List<Vector2Int> GetPath(Vector3 aGoal)
    //{
    //    List<Vector2Int> path = new List<Vector2Int>();

    //    // In the beginning for your djikstra you might want a start and goal position in gridspace!
    //    // GetPosition will return a world pos converted to gridspace
    //    // (it will always return the closest tile to the position you gave)

    //    Vector2Int start = controller.GetPosition(transform.position);


    //    Vector2Int goal = controller.GetPosition(aGoal);


    //    // you can check if a point is even walkable
    //    if (!controller.IsWalkable(start) || !controller.IsWalkable(goal))
    //    {
    //        return path;
    //    }

    //    // you can get the 8 neighbors of a tile
    //    List<Vector2Int> neighbors = controller.GetNeighbors(start);

    //    // This current acts as a marker for where i currently am in the algorithm
    //    Vector2Int current = start;

    //    for (int i = 0; i < neighbors.Count; i++)
    //    {
    //        // CanStep will see if you can actually walk to this tile FROM x to y
    //        // if the tile you want to walk to is too far away it won't work
    //        // CanStep will also do a IsWalkable check for you.
    //        if (controller.CanStep(current, neighbors[i]))
    //        {
    //            current = neighbors[i];
    //            path.Add(current);
    //        }
    //    }

    //    // The following code is just filling the path with more tiles going positive in x.
    //    // if at any point i reach a tile that i can't step on, i break the for loop.
    //    for (int i = 0; i < 100; i++)
    //    {
    //        if (controller.CanStep(current, current + new Vector2Int(1, 0)))
    //        {
    //            current = current + new Vector2Int(1, 0);
    //            path.Add(current);
    //        }
    //        else
    //        {
    //            break;
    //        }
    //    }

    //    // You can also try to shoot at a position! like the player >:)
    //    // Adding multiple at the same time means that the enemy will
    //    // stop moving and shoot until it's shoot buffer is empty

    //    // Remember! The shoot buffer is not part of the grid positions,
    //    // It only lives in world position.
    //    //controller.AddShootBuffer(transform.position + new Vector3(10, 0, 0));
    //    //controller.AddShootBuffer(transform.position + new Vector3(-10, 0, 0));
    //    //controller.AddShootBuffer(transform.position + new Vector3(0, 0, 10));
    //    //controller.AddShootBuffer(transform.position + new Vector3(0, 0, -10));

    //    return path;
    //}
}
