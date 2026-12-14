using UnityEngine;

namespace YasudaHaruto
{
    // Six consecutive guide page IDs, independent of the order of encounters.
    public sealed class GuideResultCatalog : ScriptableObject
    {
        [System.Serializable]
        public class Entry
        {
            public ENCOUNTER_SPECIES species;
            public PageData hidden;
            public PageData complete;
            [Tooltip("解放済み右ページ内で、発光後に押す画像")]
            public Sprite stamp;
            public int Bit => 1 << (complete.PageId - 20);
        }

        [SerializeField] private Entry[] m_entries;
        public Entry[] Entries => m_entries;
        public static GuideResultCatalog Load() => Resources.Load<GuideResultCatalog>("GuideResultCatalog");

        public void PrepareHiddenPages(PageData[] pages)
        {
            foreach (var entry in m_entries)
                for (int i = 0; i < pages.Length; i++)
                    if (pages[i] == entry.complete) pages[i] = entry.hidden;
        }
    }
}
