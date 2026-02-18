using Oculus.Interaction;
using Oculus.Interaction.HandGrab;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class AddToCart : MonoBehaviour
{
    private TrialController trialController;
    private HashSet<GameObject> processedProducts = new HashSet<GameObject>();

    [Header("Trial Management")]
    [SerializeField] private Transform cartSurface;
    [SerializeField] private Transform cartItemsParent;

    [Header("Cart Dimensions - Measure your cart interior")]
    [SerializeField] private float cartWidth = 0.28f;   // X dimension
    [SerializeField] private float cartDepth = 0.20f;   // Z dimension
    [SerializeField] private float cartFloorY = 0f;

    [Header("Position Offset - Adjust to move items into cart")]
    [SerializeField] private float offsetX = 0f;        // + moves items in +X local direction
    [SerializeField] private float offsetZ = 0f;        // + moves items in +Z local direction

    [Header("Grid Layout")]
    [SerializeField] private int maxColumns = 4;
    [SerializeField] private int maxRows = 3;

    [Header("Audio Feedback")]
    [SerializeField] private AudioClip addToCartSound;
    [SerializeField] private float soundVolume = 1.0f;

    // Placement tracking - items placed in grid
    private int currentColumn = 0;
    private int currentRow = 0;
    private List<PlacedItemInfo> placedItemsInfo = new List<PlacedItemInfo>();
    private List<GameObject> placedItems = new List<GameObject>();

    // Track row depths for proper row advancement
    private float[] rowDepths;
    private float[] rowStartZ;

    private class PlacedItemInfo
    {
        public int row;
        public int column;
        public float width;
        public float depth;
        public float rightEdgeX;  // Where this item's right edge is
    }

    void Start()
    {
        Debug.Log("========== AddToCart Started ==========");

        trialController = FindFirstObjectByType<TrialController>();

        if (cartItemsParent == null)
        {
            Debug.LogError("cartItemsParent is not assigned!");
        }

        rowDepths = new float[maxRows];
        rowStartZ = new float[maxRows];
        ResetPlacement();
        StartCoroutine(TestAudio());
    }

    void ResetPlacement()
    {
        currentColumn = 0;
        currentRow = 0;
        placedItemsInfo.Clear();

        // Initialize row tracking
        for (int i = 0; i < maxRows; i++)
        {
            rowDepths[i] = 0f;
            rowStartZ[i] = 0f;
        }

        // Row 0 starts at back of cart (negative Z = back in world space)
        rowStartZ[0] = -cartDepth / 2;

        Debug.Log($"Reset placement. Cart: {cartWidth}x{cartDepth}");
    }

    IEnumerator TestAudio()
    {
        yield return new WaitForSeconds(2f);
        PlayCartSound();
    }

    private void OnTriggerEnter(Collider other)
    {
        ProductData productData = other.GetComponent<ProductData>();
        if (productData == null)
        {
            productData = other.GetComponentInParent<ProductData>();
        }

        if (productData != null)
        {
            GameObject productObject = productData.gameObject;
            TrialProduct trialProduct = productData.GetComponentInParent<TrialProduct>();

            if (trialProduct == null)
            {
                Debug.LogError($"No TrialProduct found for {productData.gameObject.name}");
                return;
            }

            if (processedProducts.Contains(trialProduct.gameObject))
                return;

            processedProducts.Add(trialProduct.gameObject);
            StartCoroutine(ProcessProduct(productObject, productData, trialProduct));
        }
    }

    private IEnumerator ProcessProduct(GameObject productObject, ProductData productData, TrialProduct trialProduct)
    {
        Rigidbody rb = productObject.GetComponent<Rigidbody>();
        if (rb == null) rb = productObject.GetComponentInParent<Rigidbody>();

        if (rb != null)
        {
            while (!rb.IsSleeping())
            {
                yield return new WaitForFixedUpdate();
            }
        }

        Debug.Log($"Processing: {productData.productID}");

        if (trialController != null && trialProduct != null)
        {
            trialController.MarkProductAsPurchased(trialProduct);
        }

        PlayCartSound();
        PlaceItemInCart(productObject);

        if (trialController != null)
        {
            trialController.NextTrial();
        }
    }

    private void PlayCartSound()
    {
        if (addToCartSound == null) return;

        AudioListener listener = FindFirstObjectByType<AudioListener>();
        Vector3 pos = listener != null ? listener.transform.position : transform.position;
        AudioSource.PlayClipAtPoint(addToCartSound, pos, soundVolume);
    }

    void PlaceItemInCart(GameObject product)
    {
        // Create copy
        GameObject copy = Instantiate(product);
        copy.name = product.name + "_InCart";
        copy.transform.SetParent(cartItemsParent, false);

        // Remove interaction components
        foreach (var tp in copy.GetComponentsInChildren<TrialProduct>(true)) Destroy(tp);
        foreach (var pd in copy.GetComponentsInChildren<ProductData>(true)) Destroy(pd);
        RemoveInteractionComponents(copy);

        // Make static
        foreach (var rb in copy.GetComponentsInChildren<Rigidbody>(true))
        {
            rb.isKinematic = true;
            rb.useGravity = false;
        }

        // NO ROTATION
        copy.transform.localRotation = Quaternion.identity;
        copy.transform.localScale = product.transform.localScale;
        copy.transform.localPosition = Vector3.zero;

        // Get ACTUAL item bounds
        Bounds bounds = GetBounds(copy);
        float itemWidth = bounds.size.x;
        float itemDepth = bounds.size.z;
        float itemHeight = bounds.size.y;
        Vector3 boundsCenter = bounds.center;

        Debug.Log($"Item: {product.name}, W={itemWidth:F3}, D={itemDepth:F3}, H={itemHeight:F3}");

        // Check if we need to move to next row
        if (currentColumn >= maxColumns)
        {
            currentColumn = 0;
            currentRow++;

            // Calculate start Z for new row based on previous row's depth
            // Moving toward positive Z (toward handle/front)
            if (currentRow > 0 && currentRow < maxRows)
            {
                rowStartZ[currentRow] = rowStartZ[currentRow - 1] + rowDepths[currentRow - 1];
            }

            Debug.Log($"Moving to Row {currentRow}, startZ={rowStartZ[currentRow]:F3}");
        }

        // Calculate X position
        // Start from RIGHT (negative X in local = right in world)
        // Move toward LEFT (positive X in local = left in world)
        float xPos;
        if (currentColumn == 0)
        {
            // First item in row: start from right edge
            xPos = -cartWidth / 2 + itemWidth / 2;
        }
        else
        {
            // Find the rightmost edge of previous item in this row
            float prevRightEdge = -cartWidth / 2;
            foreach (var info in placedItemsInfo)
            {
                if (info.row == currentRow && info.rightEdgeX > prevRightEdge)
                {
                    prevRightEdge = info.rightEdgeX;
                }
            }
            // Place this item right next to it (no gap)
            xPos = prevRightEdge + itemWidth / 2;
        }

        // Calculate Z position based on current row
        // Z: negative = back, positive = front (toward handle)
        float zPos;
        if (currentRow < maxRows)
        {
            zPos = rowStartZ[currentRow] + itemDepth / 2;

            // Track the deepest item in this row
            if (itemDepth > rowDepths[currentRow])
            {
                rowDepths[currentRow] = itemDepth;
            }
        }
        else
        {
            // Overflow - stack on top or place at front
            zPos = cartDepth / 2 - itemDepth / 2;
        }

        // Y position
        float yPos = cartFloorY + itemHeight / 2 - boundsCenter.y;

        // Apply offsets to shift entire placement area
        Vector3 position = new Vector3(xPos + offsetX, yPos, zPos + offsetZ);
        copy.transform.localPosition = position;

        Debug.Log($"Final position with offset: {position}");

        // Store item info
        PlacedItemInfo itemInfo = new PlacedItemInfo
        {
            row = currentRow,
            column = currentColumn,
            width = itemWidth,
            depth = itemDepth,
            rightEdgeX = xPos + itemWidth / 2  // Right edge of this item
        };
        placedItemsInfo.Add(itemInfo);

        Debug.Log($"Placed R{currentRow}C{currentColumn}: X={xPos:F3}, Z={zPos:F3}");

        currentColumn++;
        placedItems.Add(copy);

        StartCoroutine(HideOriginal(product));
    }

    Bounds GetBounds(GameObject obj)
    {
        Renderer[] renderers = obj.GetComponentsInChildren<Renderer>();

        if (renderers.Length == 0)
        {
            return new Bounds(Vector3.zero, Vector3.one * 0.05f);
        }

        Bounds bounds = new Bounds();
        bool first = true;

        foreach (Renderer r in renderers)
        {
            Vector3 localCenter = obj.transform.InverseTransformPoint(r.bounds.center);
            Vector3 localSize = r.bounds.size;

            if (first)
            {
                bounds = new Bounds(localCenter, localSize);
                first = false;
            }
            else
            {
                bounds.Encapsulate(new Bounds(localCenter, localSize));
            }
        }

        return bounds;
    }

    IEnumerator HideOriginal(GameObject product)
    {
        yield return new WaitForSeconds(0.1f);
        product.SetActive(false);
    }

    void RemoveInteractionComponents(GameObject obj)
    {
        foreach (var c in obj.GetComponentsInChildren<HandGrabInteractable>(true)) Destroy(c);
        foreach (var c in obj.GetComponentsInChildren<HandGrabInteractor>(true)) Destroy(c);
        foreach (var c in obj.GetComponentsInChildren<HandGrabPose>(true)) Destroy(c);
        foreach (var c in obj.GetComponentsInChildren<GrabInteractable>(true)) Destroy(c);
        foreach (var c in obj.GetComponentsInChildren<GrabInteractor>(true)) Destroy(c);
        foreach (var c in obj.GetComponentsInChildren<Grabbable>(true)) Destroy(c);
        foreach (var c in obj.GetComponentsInChildren<DistanceGrabInteractable>(true)) Destroy(c);
        foreach (var c in obj.GetComponentsInChildren<DistanceGrabInteractor>(true)) Destroy(c);
        foreach (var c in obj.GetComponentsInChildren<SnapInteractable>(true)) Destroy(c);
        foreach (var c in obj.GetComponentsInChildren<SnapInteractor>(true)) Destroy(c);
        foreach (var c in obj.GetComponentsInChildren<TouchHandGrabInteractable>(true)) Destroy(c);
        foreach (var c in obj.GetComponentsInChildren<RayInteractable>(true)) Destroy(c);
        foreach (var c in obj.GetComponentsInChildren<RayInteractor>(true)) Destroy(c);
        foreach (var c in obj.GetComponentsInChildren<PokeInteractable>(true)) Destroy(c);
        foreach (var c in obj.GetComponentsInChildren<PokeInteractor>(true)) Destroy(c);

        foreach (var c in obj.GetComponentsInChildren<Component>(true))
        {
            if (c != null && c.GetType().Namespace != null &&
                c.GetType().Namespace.StartsWith("Oculus.Interaction") &&
                !(c is Transform))
            {
                Destroy(c);
            }
        }
    }

    public void ClearCartItems()
    {
        foreach (var item in placedItems)
        {
            if (item != null) Destroy(item);
        }
        placedItems.Clear();
        processedProducts.Clear();
        ResetPlacement();
        Debug.Log("Cart cleared");
    }

    // Visualize in editor
    void OnDrawGizmosSelected()
    {
        if (cartItemsParent == null) return;

        Gizmos.matrix = cartItemsParent.localToWorldMatrix;

        // Cart boundary
        Gizmos.color = Color.green;
        Gizmos.DrawWireCube(new Vector3(0, 0.05f, 0), new Vector3(cartWidth, 0.1f, cartDepth));

        // Start corner (RIGHT-BACK = negative X, negative Z)
        Gizmos.color = Color.red;
        Gizmos.DrawSphere(new Vector3(-cartWidth / 2, 0, -cartDepth / 2), 0.015f);

        // Show grid cells
        Gizmos.color = new Color(1, 1, 0, 0.3f);
        float cellW = cartWidth / maxColumns;
        float cellD = cartDepth / maxRows;
        for (int r = 0; r < maxRows; r++)
        {
            for (int c = 0; c < maxColumns; c++)
            {
                float x = -cartWidth / 2 + c * cellW + cellW / 2;
                float z = -cartDepth / 2 + r * cellD + cellD / 2;
                Gizmos.DrawWireCube(new Vector3(x, 0.02f, z), new Vector3(cellW * 0.95f, 0.01f, cellD * 0.95f));
            }
        }
    }

    // RUNTIME debug visualization - shows where items SHOULD be placed
    void OnDrawGizmos()
    {
        if (cartItemsParent == null || !Application.isPlaying) return;

        // Draw axes at cartItemsParent origin to show orientation
        Vector3 origin = cartItemsParent.position;

        // X axis (Red) - should point LEFT in cart
        Gizmos.color = Color.red;
        Gizmos.DrawLine(origin, origin + cartItemsParent.right * 0.2f);

        // Z axis (Blue) - should point toward handle/FRONT
        Gizmos.color = Color.blue;
        Gizmos.DrawLine(origin, origin + cartItemsParent.forward * 0.2f);

        // Y axis (Green) - should point UP
        Gizmos.color = Color.green;
        Gizmos.DrawLine(origin, origin + cartItemsParent.up * 0.2f);

        // Draw cart boundary in world space
        Gizmos.matrix = cartItemsParent.localToWorldMatrix;
        Gizmos.color = Color.cyan;
        Gizmos.DrawWireCube(new Vector3(0, 0.05f, 0), new Vector3(cartWidth, 0.1f, cartDepth));

        // Mark the center point
        Gizmos.color = Color.yellow;
        Gizmos.DrawSphere(Vector3.zero, 0.02f);
    }
}
