using Unity.Netcode;
using UnityEngine;
using VanPursuit.Lobby;

namespace VanPursuit.Gameplay
{
    public class RoleInputRouter : NetworkBehaviour
    {
        [SerializeField] private CharacterRole localRole = CharacterRole.None;
        [SerializeField] private VehicleController percyVehicle;
        [SerializeField] private VehicleController tangoVehicle;
        [SerializeField] private VehicleController bravoVehicle;
        [SerializeField] private BanditThrowController banditThrowController;
        [SerializeField] private GadgetCooldown gadgetCooldown;

        [Header("Input Axes")]
        [SerializeField] private string steerAxisName = "Horizontal";
        [SerializeField] private KeyCode throwKey = KeyCode.Space;
        [SerializeField] private KeyCode gadgetKey = KeyCode.LeftShift;

        private void Update()
        {
            if (!IsOwner && Application.platform != RuntimePlatform.tvOS)
            {
                return;
            }

            float steer = Input.GetAxisRaw(steerAxisName);
            bool throwPressed = Input.GetKeyDown(throwKey);
            bool gadgetPressed = Input.GetKeyDown(gadgetKey);

            switch (localRole)
            {
                case CharacterRole.PercyDriver:
                    if (percyVehicle != null)
                    {
                        percyVehicle.SetSteerInput(steer);
                    }
                    break;
                case CharacterRole.Tango:
                    if (tangoVehicle != null)
                    {
                        tangoVehicle.SetSteerInput(steer);
                    }
                    if (gadgetPressed && gadgetCooldown != null)
                    {
                        gadgetCooldown.TryActivateSlowdown();
                    }
                    break;
                case CharacterRole.Bravo:
                    if (bravoVehicle != null)
                    {
                        bravoVehicle.SetSteerInput(steer);
                    }
                    if (gadgetPressed && gadgetCooldown != null)
                    {
                        gadgetCooldown.TryActivateSlowdown();
                    }
                    break;
                case CharacterRole.BanditA:
                case CharacterRole.BanditB:
                    if (throwPressed && banditThrowController != null)
                    {
                        banditThrowController.TryThrow();
                    }
                    break;
            }
        }

        public void SetLocalRole(CharacterRole role)
        {
            localRole = role;
        }
    }
}
