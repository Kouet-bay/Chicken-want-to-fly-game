using UnityEngine;

public class ReturnState : EnemyState
{
    public ReturnState(Enemy enemy) : base(enemy) { }

    public override void Enter()
    {
        
        if (enemy.Agent != null)
        {
            enemy.Agent.isStopped = false;
            
            enemy.Agent.SetDestination(enemy.SpawnPosition); 
        }
    }

    public override void Tick(float deltaTime)
    {
        if (enemy.Player != null)
        {
            
            float distance = Vector3.Distance(enemy.transform.position, enemy.Player.transform.position);
            if (distance <= enemy.VisionRange)
            {
                
                enemy.TransitionTo(new ChaseState(enemy));
                return;
            }
        }

        
        if (enemy.Agent != null && !enemy.Agent.pathPending && enemy.Agent.remainingDistance <= enemy.Agent.stoppingDistance)
        {
            // Reached the initial position, transition to idle state
            enemy.TransitionTo(new IdleState(enemy));
        }
    }
}