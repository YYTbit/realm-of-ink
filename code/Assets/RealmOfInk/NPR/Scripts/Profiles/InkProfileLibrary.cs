
using System.Collections.Generic;
using UnityEngine;

namespace RealmOfInk.NPR
{
    [CreateAssetMenu(fileName = "InkProfileLibrary", menuName = "RealmOfInk/NPR/Ink Profile Library")]
    public sealed class InkProfileLibrary : ScriptableObject
    {
        [SerializeField] private InkProfile defaultProfile;
        [SerializeField] private List<InkProfile> profiles = new();

        public InkProfile DefaultProfile => defaultProfile;
        public IReadOnlyList<InkProfile> Profiles => profiles;

        public InkProfile GetProfile(InkProfile profile)
        {
            return profile != null ? profile : defaultProfile;
        }
    }
}
