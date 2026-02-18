using System.ComponentModel;
using UnityEngine;

namespace VRShoppingExperiment
{
    public class TrialProduct : MonoBehaviour
    {
        [ReadOnly] public int productID;

        private void OnEnable()
        {
            transform.hideFlags = HideFlags.NotEditable;
        }

#if UNITY_EDITOR
        private void OnValidate()
        {
            transform.hideFlags = HideFlags.NotEditable;
        }
#endif
    }
}
