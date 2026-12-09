using System.Runtime.CompilerServices;
using UnityEngine;
using UnityEngine.AI;

public class EnemyScript : MonoBehaviour
{

    [SerializeField] Transform target;

    [SerializeField] float chaseRange = 5.0f;

    [SerializeField] float turnSpeed = 5.0f;

    // Roars played the first time this raptor notices the player (or gets shot).
    [SerializeField] AudioClip[] roarSounds;

    float distanceToTarget = Mathf.Infinity;

    private bool isProvoked = false;

    NavMeshAgent nma;

    EnemyHealth health;

    // Start is called once before the first execution of Update after the MonoBehaviour is created
    void Start()
    {
        nma = GetComponent<NavMeshAgent>();

        health = GetComponent<EnemyHealth>();
    }

    // Update is called once per frame
    void Update()

    {
        if (health.isDead)

        {
            enabled = false;

            nma.enabled = false;
            
            return;
        }

        distanceToTarget = Vector3.Distance(target.position, transform.position);

        if (isProvoked)
        {
            EngageTarget(); // No defined yet
        }

        else if (distanceToTarget <= chaseRange)
        {
                isProvoked = true;
                SoundPlayer.PlayAt(roarSounds, transform.position);
           }
        }

        void EngageTarget()
        {

            FaceTarget();
            if(distanceToTarget >= nma.stoppingDistance)
            {
                ChaseTarget();
            }

            if(distanceToTarget <= nma.stoppingDistance)
            {
                AttackTarget();
            }

        }
   
        
        private void ChaseTarget()
        {

            GetComponentInChildren<Animator>().SetBool("attack", false);

        GetComponentInChildren<Animator>().SetTrigger("run");

            nma.SetDestination(target.position);
        }

        private void AttackTarget()
        {

        GetComponentInChildren<Animator>().SetBool("attack", true);

            // Temp for now to show that the enemy is attaacking
            // print(name + " is attacking " + target.name);
        }
        
        private void FaceTarget()
        { 
            Vector3 direction = (target.position - transform.position).normalized;

            Quaternion lookRotation = Quaternion.LookRotation(new Vector3(direction.x, 0, direction.z));

            transform.rotation = Quaternion.Slerp(transform.rotation, lookRotation, Time.deltaTime * turnSpeed);
        }

        public void OnDamageTaken()
        {
            // Roar if this is the first time it noticed the player.
            if (!isProvoked)
            {
                SoundPlayer.PlayAt(roarSounds, transform.position);
            }
            isProvoked = true;
        }

        void OnDrawGizmosSelected()
        {
            // Display the chase radius when selected
            Gizmos.color = Color.red; // Choose a color
            Gizmos.DrawWireSphere(transform.position, chaseRange);
        }

    

}