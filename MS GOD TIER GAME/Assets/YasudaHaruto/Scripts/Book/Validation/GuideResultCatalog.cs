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
