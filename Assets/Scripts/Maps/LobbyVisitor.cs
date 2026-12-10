using UnityEngine;

namespace TopDownGame.Maps
{
    /// <summary>Walks a builder-validated plaza loop without player/combat/save components or solid colliders.</summary>
    [RequireComponent(typeof(Rigidbody2D))]
    public sealed class LobbyVisitor : MonoBehaviour
    {
        [Header("Authored plaza loop")]
        [SerializeField] private Vector2[] route;
        [SerializeField, Min(0.1f)] private float speed = 0.8f;
        [SerializeField, Min(0.1f)] private float acceleration = 2.8f;
        [SerializeField, Min(0)] private float restDuration = 3f;
        [SerializeField, Min(0)] private float initialDelay;
        [SerializeField] private float[] stopDurations;
        private Rigidbody2D body;
        private Transform player;
        public int RoutePointCount => route == null ? 0 : route.Length;
        private Vector2 velocity;
        private float remainingRest;
        private int destination;
        public Vector2 Velocity => velocity;
        public float DistanceTravelled { get; private set; }
        public bool IsResting => remainingRest > 0;
        public int RestingAtIndex => IsResting ? lastStop : -1;
        private int lastStop = -1;

        private void Awake()
        {
            body=GetComponent<Rigidbody2D>();
            remainingRest=initialDelay;
            var actor=GameObject.FindGameObjectWithTag("Player"); player=actor!=null?actor.transform:null;
            destination=route!=null && route.Length>1 ? 1 : 0;
        }
        private void FixedUpdate()
        {
            if(route==null || route.Length<2){velocity=Vector2.zero;return;}
            if(remainingRest>0){remainingRest=Mathf.Max(0,remainingRest-Time.fixedDeltaTime);velocity=Vector2.zero;return;}
            Vector2 displacement=route[destination]-body.position;
            float distance=displacement.magnitude;
            if(distance<0.025f)
            {
                body.MovePosition(route[destination]);
                velocity = Vector2.zero;
                lastStop = destination;
                remainingRest = stopDurations != null && stopDurations.Length == route.Length
                    ? stopDurations[destination] : restDuration;
                destination = (destination + 1) % route.Length;
                return;
            }

            Vector2 direction = displacement / distance;
            float clearDistance = distance;
            if (player != null)
            {
                Vector2 offset = (Vector2)player.position - body.position;
                float ahead = Vector2.Dot(offset, direction);
                float lateral = (offset - direction * ahead).sqrMagnitude;
                if (ahead > 0f && lateral < 0.48f * 0.48f)
                    clearDistance = Mathf.Min(distance, Mathf.Max(0f, ahead - 0.64f));
            }
            float brakingSpeed = Mathf.Sqrt(2f * acceleration * clearDistance);
            Vector2 desired = direction * Mathf.Min(speed, brakingSpeed);
            velocity = Vector2.MoveTowards(velocity, desired, acceleration * Time.fixedDeltaTime);
            Vector2 step = direction * Mathf.Min(clearDistance, velocity.magnitude * Time.fixedDeltaTime);
            if (clearDistance == 0f) velocity = Vector2.zero;
            body.MovePosition(body.position+step);DistanceTravelled+=step.magnitude;
        }
        private void OnDisable(){velocity=Vector2.zero;}
    }
}
