using UnityEngine;

public class PatrolState : EnemyState
{
    private int currentWaypointIndex = 0;
    
    
    private float waitTimer = 0f;
    private float waitDuration = 2.0f; 
    private bool isWaiting = false;

    public PatrolState(Enemy enemy) : base(enemy) { }

    public override void Enter()
    {
        if (enemy.PatrolPoints == null || enemy.PatrolPoints.Length == 0)
        {
            Debug.LogWarning("No patrol points set for the enemy.");
            return;
        }

        if (enemy.Agent != null && enemy.Agent.isOnNavMesh)
        {
            enemy.Agent.isStopped = false;
        }

        isWaiting = false;
        currentWaypointIndex = FindClosestPointIndex(); 
        
        MoveToCurrentWaypoint();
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

        
        if (isWaiting)
        {
            waitTimer -= deltaTime;
            
           
            if (waitTimer <= 0f)
            {
                isWaiting = false;
                currentWaypointIndex = (currentWaypointIndex + 1) % enemy.PatrolPoints.Length;
                MoveToCurrentWaypoint();
            }
            return;
        }

        
        if (enemy.Agent != null && enemy.Agent.isOnNavMesh && !enemy.Agent.pathPending)
        {
            if (enemy.Agent.remainingDistance <= enemy.Agent.stoppingDistance)
            {
                if (!enemy.Agent.hasPath || enemy.Agent.velocity.sqrMagnitude == 0f)
                {
                    
                    StartWaitingAtPoint();
                }
            }
        }
    }

    private void MoveToCurrentWaypoint()
    {
        enemy.SetMovementState(1); 
        if (enemy.Agent != null && enemy.Agent.isOnNavMesh && enemy.PatrolPoints.Length > 0)
        {
            enemy.Agent.isStopped = false;
            enemy.Agent.SetDestination(enemy.PatrolPoints[currentWaypointIndex].position);
        }
    }

    private void StartWaitingAtPoint()
    {
        isWaiting = true;
        waitTimer = waitDuration;
        
        enemy.SetMovementState(0); 
        if (enemy.Agent != null && enemy.Agent.isOnNavMesh)
        {
            enemy.Agent.isStopped = true; 
        }
    }

    private int FindClosestPointIndex()
    {
        int closestIndex = 0;
        float closestDistance = float.MaxValue;

        for (int i = 0; i < enemy.PatrolPoints.Length; i++)
        {
            float distance = Vector3.Distance(enemy.transform.position, enemy.PatrolPoints[i].position);
            if (distance < closestDistance)
            {
                closestDistance = distance;
                closestIndex = i;
            }
        }
        return closestIndex;
    }
}