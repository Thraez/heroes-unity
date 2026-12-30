using UnityEngine;

namespace Heroes.Presentation
{
    public sealed partial class HeroesGame
    {
        /// <summary>A copy of the gem as cell j shows it now, its hero's face or special mark too, centred on <paramref name="parent"/>.
        /// While a step's events play the cells still show the board from before it. Null for an empty cell.</summary>
        public RectTransform GemCopy(int j, Transform parent)
        {
            var v = j >= 0 && j < FightLayout.Cells ? cells[j] : null; if (v == null || !v.gem.gameObject.activeSelf) return null;
            var root = PNode(parent, "GemCopy", 176);
            void Add(GameObject from)
            {
                if (from == null || !from.activeSelf) return;
                var rt = (RectTransform)Instantiate(from, root).transform;
                rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(0.5f, 0.5f); rt.anchoredPosition = Vector2.zero; rt.localScale = Vector3.one; rt.localRotation = Quaternion.identity;
            }
            Add(v.gem.gameObject); Add(v.mark.gameObject); if (cellHud[j] != null) Add(cellHud[j].over.gameObject);
            return root;
        }
    }
}
