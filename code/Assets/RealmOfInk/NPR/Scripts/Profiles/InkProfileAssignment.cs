
using UnityEngine;

namespace RealmOfInk.NPR
{
    [DisallowMultipleComponent]
    [RequireComponent(typeof(Renderer))]
    public sealed class InkProfileAssignment : MonoBehaviour
    {
        [SerializeField] private InkProfile profile;

        public InkProfile Profile => profile;

        public void SetProfile(InkProfile value)
        {
            profile = value;
        }
    }
}
