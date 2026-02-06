using UnityEngine;

namespace ReactUI.Collectibles
{
    /// <summary>
    /// Represents a collectible coin in the game.
    /// The coin has a trigger collider and can optionally animate.
    /// Collection is handled by the CoinCollector component on the player.
    /// </summary>
    [RequireComponent(typeof(Collider2D))]
    public class Coin : MonoBehaviour
    {
        [Header("Animation Settings")]
        [SerializeField] private bool enableBobAnimation = true;
        [SerializeField] private float bobSpeed = 2f;
        [SerializeField] private float bobHeight = 0.1f;

        [SerializeField] private bool enableRotation = false;
        [SerializeField] private float rotationSpeed = 90f;

        [Header("Audio")]
        [SerializeField] private AudioClip collectSound;
        [SerializeField] [Range(0f, 1f)] private float collectSoundVolume = 1f;

        private Vector3 startPosition;
        private float animationOffset;

        private void Start()
        {
            startPosition = transform.position;
            
            // Randomize animation offset so coins don't all bob in sync
            animationOffset = Random.Range(0f, Mathf.PI * 2f);

            // Ensure the collider is set as a trigger
            Collider2D col = GetComponent<Collider2D>();
            if (col != null && !col.isTrigger)
            {
                col.isTrigger = true;
                Debug.LogWarning($"Coin '{gameObject.name}' collider was not set as trigger. Fixed automatically.");
            }

            // Ensure the tag is set correctly
            if (!gameObject.CompareTag("Coin"))
            {
                Debug.LogWarning($"Coin '{gameObject.name}' does not have 'Coin' tag. Please set the tag to 'Coin' for collection to work.");
            }
        }

        private void Update()
        {
            if (enableBobAnimation)
            {
                AnimateBob();
            }

            if (enableRotation)
            {
                AnimateRotation();
            }
        }

        /// <summary>
        /// Animates the coin bobbing up and down.
        /// </summary>
        private void AnimateBob()
        {
            float newY = startPosition.y + Mathf.Sin((Time.time * bobSpeed) + animationOffset) * bobHeight;
            transform.position = new Vector3(startPosition.x, newY, startPosition.z);
        }

        /// <summary>
        /// Animates the coin rotating (useful for 3D-style coins).
        /// </summary>
        private void AnimateRotation()
        {
            transform.Rotate(Vector3.forward, rotationSpeed * Time.deltaTime);
        }

        /// <summary>
        /// Called when the coin is collected. Can be used for visual/audio feedback.
        /// Note: The actual destruction is handled by CoinCollector.
        /// </summary>
        public void OnCollected()
        {
            // Play collection sound if assigned
            if (collectSound != null)
            {
                AudioSource.PlayClipAtPoint(collectSound, transform.position, collectSoundVolume);
            }
        }

        /// <summary>
        /// Gets the value of this coin (for future use with different coin types).
        /// </summary>
        public virtual int GetValue()
        {
            return 1;
        }

        private void OnDrawGizmosSelected()
        {
            // Visualize the bob range in the editor
            if (enableBobAnimation)
            {
                Gizmos.color = Color.yellow;
                Vector3 pos = Application.isPlaying ? startPosition : transform.position;
                Gizmos.DrawLine(
                    new Vector3(pos.x, pos.y - bobHeight, pos.z),
                    new Vector3(pos.x, pos.y + bobHeight, pos.z)
                );
            }
        }
    }
}
