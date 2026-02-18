using UnityEngine;
using UnityEditor;

[CustomEditor(typeof(AddToCart))]
public class ClearCartButton : Editor
{
    public override void OnInspectorGUI()
    {
        DrawDefaultInspector();

        AddToCart script = (AddToCart)target;

        GUILayout.Space(10);

        if (GUILayout.Button("Clear All Cart Items", GUILayout.Height(40)))
        {
            if (EditorUtility.DisplayDialog("Clear Cart",
                "This will delete all items in the cart. Continue?",
                "Yes", "Cancel"))
            {
                script.ClearCartItems();
                Debug.Log("Cart cleared!");
            }
        }
    }
}
