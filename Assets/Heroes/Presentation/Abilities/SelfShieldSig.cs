using System;
using UnityEngine;

namespace Heroes.Presentation.Abilities
{
    /// <summary>What is left of Orrin's drawn tower shield: the card shake, which Brann's revive also uses (ReviveSig.Hop).</summary>
    static class SelfShieldSig
    {
        /// <summary>
        /// Shakes a hero card at the slam by adding an offset to its position after the HUD has posed it this frame
        /// (HeroesGame sets the card position in Update; this runs in LateUpdate). It takes back last frame's offset only
        /// when the card is still where it left it, so it never drifts whether or not the HUD re-posed the card, and it
        /// takes the offset back when the payoff is destroyed. The offset comes from <see cref="offset"/> (zero = still).
        /// </summary>
        public sealed class CardShake : MonoBehaviour
        {
            public RectTransform card;
            public Func<Vector2> offset;
            Vector2 applied, lastSet; bool has;

            void LateUpdate()
            {
                if (card == null || offset == null) return;
                var p = card.anchoredPosition;
                if (has && p == lastSet) p -= applied;
                applied = offset();
                p += applied;
                card.anchoredPosition = p; lastSet = p; has = true;
            }

            void OnDestroy()
            {
                if (card != null && has && card.anchoredPosition == lastSet) card.anchoredPosition -= applied;
                has = false;
            }
        }
    }
}
