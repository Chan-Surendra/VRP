using UnityEngine;

/// <summary>
/// Helper script to visualize the cart placement area in the Scene view
/// Attach this to your CartItems_Organized object to debug placement issues
/// </summary>
public class CartDebugVisualizer : MonoBehaviour
{
    [Header("Debug Visualization")]
    [SerializeField] private Transform cartSurface; // Reference to the cart surface
    [SerializeField] private float gridMargin = 0.02f; // Should match AddToCart settings
    [SerializeField] private bool showGrid = true;
    [SerializeField] private bool showItemBounds = true;
    [SerializeField] private Color gridColor = Color.yellow;
    [SerializeField] private Color itemBoundsColor = Color.green;

    private void OnDrawGizmos()
    {
        if (cartSurface == null) return;

        // Get surface size
        Renderer surfaceRenderer = cartSurface.GetComponent<Renderer>();
        Vector3 surfaceSize;

        if (surfaceRenderer != null)
        {
            surfaceSize = surfaceRenderer.bounds.size;
        }
        else
        {
            surfaceSize = new Vector3(
                cartSurface.localScale.x,
                cartSurface.localScale.y,
                cartSurface.localScale.z
            );
        }

        float surfaceWidth = surfaceSize.x;
        float surfaceDepth = surfaceSize.z;

        // Calculate boundaries
        float minX = -surfaceWidth / 2 + gridMargin;
        float maxX = surfaceWidth / 2 - gridMargin;
        float minZ = -surfaceDepth / 2 + gridMargin;
        float maxZ = surfaceDepth / 2 - gridMargin;

        // Show the placement area boundary
        if (showGrid)
        {
            Gizmos.color = gridColor;
            Gizmos.matrix = transform.localToWorldMatrix;

            // Draw the placement area outline
            Vector3 bottomLeft = new Vector3(minX, 0, minZ);
            Vector3 bottomRight = new Vector3(maxX, 0, minZ);
            Vector3 topLeft = new Vector3(minX, 0, maxZ);
            Vector3 topRight = new Vector3(maxX, 0, maxZ);

            Gizmos.DrawLine(bottomLeft, bottomRight);
            Gizmos.DrawLine(bottomRight, topRight);
            Gizmos.DrawLine(topRight, topLeft);
            Gizmos.DrawLine(topLeft, bottomLeft);

            // Draw vertical lines to show 3D volume
            Gizmos.DrawLine(bottomLeft, bottomLeft + Vector3.up * 0.3f);
            Gizmos.DrawLine(bottomRight, bottomRight + Vector3.up * 0.3f);
            Gizmos.DrawLine(topLeft, topLeft + Vector3.up * 0.3f);
            Gizmos.DrawLine(topRight, topRight + Vector3.up * 0.3f);
        }

        // Show bounds of all items in the cart
        if (showItemBounds)
        {
            Gizmos.color = itemBoundsColor;
            foreach (Transform child in transform)
            {
                Renderer[] renderers = child.GetComponentsInChildren<Renderer>();
                foreach (Renderer renderer in renderers)
                {
                    Gizmos.DrawWireCube(renderer.bounds.center, renderer.bounds.size);
                }
            }
        }
    }

    // Draw text labels in Scene view
    private void OnDrawGizmosSelected()
    {
        if (cartSurface == null) return;

        // Get surface size
        Renderer surfaceRenderer = cartSurface.GetComponent<Renderer>();
        if (surfaceRenderer != null)
        {
            Vector3 surfaceSize = surfaceRenderer.bounds.size;

            // Draw helpful label
            GUIStyle style = new GUIStyle();
            style.normal.textColor = Color.white;
            style.fontSize = 12;

#if UNITY_EDITOR
            UnityEditor.Handles.Label(
                transform.position + Vector3.up * 0.4f,
                $"Cart Placement Area\nWidth: {surfaceSize.x:F2}m, Depth: {surfaceSize.z:F2}m\nItems: {transform.childCount}",
                style
            );
#endif
        }
    }
}
