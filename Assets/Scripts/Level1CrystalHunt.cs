using PipiLostGarden.UI;
using UnityEngine;

namespace PipiLostGarden
{
    public sealed class Level1CrystalHunt : MonoBehaviour
    {
        private const float RevealDistance = 1.6f;
        private const float HideDistance = 1.9f;
        private const float PickupDistance = 0.7f;

        [SerializeField] private Transform[] crystals;

        private Level1PipiSpawn _pipi;
        private Level1UIManager _hud;
        private bool[] _collected;
        private int _found;
        private bool _showingHint;

        public void Configure(Transform[] targets)
        {
            crystals = targets;
            HideCrystals();
        }

        private void Start()
        {
            _pipi = FindAnyObjectByType<Level1PipiSpawn>();
            _hud = FindAnyObjectByType<Level1UIManager>();
            if (crystals != null)
            {
                _collected = new bool[crystals.Length];
                HideCrystals();
            }
        }

        private void HideCrystals()
        {
            foreach (Transform crystal in crystals)
            {
                if (crystal != null)
                {
                    crystal.gameObject.SetActive(false);
                }
            }
        }

        private void Update()
        {
            if (_pipi == null || _pipi.IsRespawning || _hud == null || _hud.IsPaused || crystals == null)
            {
                return;
            }

            bool needsSmallHint = false;
            for (int i = 0; i < crystals.Length; i++)
            {
                Transform crystal = crystals[i];
                if (crystal == null || _collected[i])
                {
                    continue;
                }

                float distance = (crystal.position - _pipi.transform.position).sqrMagnitude;
                bool underBench = i == crystals.Length - 1;
                bool canReach = !underBench || _hud.CurrentSizeMode == PipiSizeMode.Small;
                bool visible = crystal.gameObject.activeSelf;
                float range = visible ? HideDistance : RevealDistance;
                bool shouldReveal = canReach && distance <= range * range;
                if (visible != shouldReveal)
                {
                    crystal.gameObject.SetActive(shouldReveal);
                }

                needsSmallHint |= !canReach && distance <= RevealDistance * RevealDistance;
                if (!shouldReveal || distance > PickupDistance * PickupDistance)
                {
                    continue;
                }

                _collected[i] = true;
                crystal.gameObject.SetActive(false);
                _hud.SetEnergyCount(++_found, crystals.Length);
                if (_found == crystals.Length)
                {
                    _hud.ShowLevelComplete();
                    return;
                }
            }

            if (_showingHint != needsSmallHint)
            {
                _showingHint = needsSmallHint;
                if (needsSmallHint)
                {
                    _hud.ShowTutorialMessage("Ada kilau di bawah bangku. Coba mengecil (E).");
                }
                else
                {
                    _hud.SetTutorialStep(Level1TutorialStep.Move);
                }
            }
        }
    }
}
