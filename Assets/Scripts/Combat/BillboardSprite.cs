using UnityEngine;

namespace FirePillar.Combat
{
    /// <summary>
    /// Keeps a sprite facing the active camera while locking the vertical axis
    /// so characters remain upright on the board.
    /// </summary>
    [RequireComponent(typeof(SpriteRenderer))]
    public class BillboardSprite : MonoBehaviour
    {
        public bool LockVerticalAxis = true;

        private SpriteRenderer spriteRenderer;

        private void Awake()
        {
            spriteRenderer = GetComponent<SpriteRenderer>();
            if (spriteRenderer != null)
            {
                spriteRenderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                spriteRenderer.receiveShadows = false;
            }
        }

        private void LateUpdate()
        {
            var cam = Camera.main;
            if (cam == null)
                return;

            Vector3 direction = cam.transform.position - transform.position;
            if (LockVerticalAxis)
            {
                direction.y = 0f;
                if (direction.sqrMagnitude < 0.0001f)
                {
                    Vector3 forward = cam.transform.forward;
                    direction = new Vector3(forward.x, 0f, forward.z);
                }
            }

            if (direction.sqrMagnitude < 0.0001f)
                direction = Vector3.forward;

            if (direction.sqrMagnitude < 0.0001f)
                return;

            transform.rotation = Quaternion.LookRotation(direction.normalized, Vector3.up);
        }
    }
}
