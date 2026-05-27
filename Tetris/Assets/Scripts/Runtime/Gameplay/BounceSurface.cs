using UnityEngine;

namespace AIGame.Tetris
{
    public sealed class BounceSurface : MonoBehaviour
    {
        [SerializeField] private float bounceMultiplier = 1f;
        [SerializeField] private float minimumBounceSpeed = 1.15f;

        public float BounceMultiplier
        {
            get => bounceMultiplier;
            set => bounceMultiplier = value;
        }

        public float MinimumBounceSpeed
        {
            get => minimumBounceSpeed;
            set => minimumBounceSpeed = value;
        }
    }
}
