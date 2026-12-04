using UnityEngine;

namespace PenguinLife.IceFishing
{
    /// <summary>Data for one kind of fish. Edit the list on the IceFishingGame component to tune.</summary>
    [System.Serializable]
    public class FishType
    {
        public string name = "Fish";
        public int points = 1;
        [Tooltip("Swim speed in world units per second")] public float speed = 1.2f;
        [Tooltip("Visual scale and how easy it is to hook")] public float size = 0.5f;
        public Color color = Color.gray;
        [Range(0f, 1f), Tooltip("How easily it is scared by fast hooks and strikes")] public float skittishness = 0.2f;
        [Range(0f, 1f), Tooltip("Chance it gets interested in a still, baited hook")] public float baitAttraction = 0.8f;
        [Tooltip("Relative spawn chance")] public float spawnWeight = 1f;
        [Range(0f, 1f), Tooltip("Depth band it likes. 0 = pond floor, 1 = just under the ice")] public float minDepth01 = 0f;
        [Range(0f, 1f)] public float maxDepth01 = 1f;

        public static FishType[] Defaults()
        {
            return new[]
            {
                new FishType { name = "Minnow", points = 1, speed = 1.3f, size = 0.45f,
                    color = new Color(0.66f, 0.76f, 0.86f), skittishness = 0.2f, baitAttraction = 0.85f,
                    spawnWeight = 0.55f, minDepth01 = 0.5f, maxDepth01 = 0.95f },
                new FishType { name = "Arctic Cod", points = 3, speed = 1.9f, size = 0.7f,
                    color = new Color(0.36f, 0.66f, 0.48f), skittishness = 0.5f, baitAttraction = 0.6f,
                    spawnWeight = 0.32f, minDepth01 = 0.2f, maxDepth01 = 0.75f },
                new FishType { name = "Golden Salmon", points = 8, speed = 2.8f, size = 0.8f,
                    color = new Color(1f, 0.78f, 0.15f), skittishness = 0.9f, baitAttraction = 0.3f,
                    spawnWeight = 0.13f, minDepth01 = 0.02f, maxDepth01 = 0.4f },
            };
        }
    }
}
