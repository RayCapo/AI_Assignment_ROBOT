using UnityEngine;

public enum DamageSource
{
    Bullet,
    Fire,
    Electricity,
}
public interface IDamageable 
{
    public void TakeDamage(float someDamage, Vector3 FromDirection = new Vector3(), DamageSource aSource = DamageSource.Bullet);
}
