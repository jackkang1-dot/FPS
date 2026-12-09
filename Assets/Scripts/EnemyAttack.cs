using UnityEngine;

public class EnemyAttack : MonoBehaviour
{

    PlayerHealth target;

    [SerializeField] float damage = 40f;

    // Screeches played each time the raptor bites.
    [SerializeField] AudioClip[] attackSounds;

    void Start()
    {
        target = FindAnyObjectByType<PlayerHealth>();
    }

    public void AttackHitEvent()
    {
        if (target == null)
        {
            return;
        }

        // print("Ouch!");
        target.TakeDamage(damage);

        target.GetComponent<DisplayDamage>().ShowDamageImpact();

        SoundPlayer.PlayAt(attackSounds, transform.position);
    }
}