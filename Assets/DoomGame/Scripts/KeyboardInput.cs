using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class KeyboardInput : MonoBehaviour {
	[SerializeField] private PlayerControls controller = null;
	[SerializeField] private WeaponManager weaponManager = null;
	
	// Update se llama una vez por cuadro
	void Update ()
	{
		if (Doom.isPaused)
			return;

		// Mover
		controller.SetInput (new Vector2 (Input.GetAxis ("Horizontal"), Input.GetAxis ("Vertical")));

		// Usar elementos del entorno
		if (Input.GetKeyDown (KeyCode.Space)) {
			controller.TryUse ();
		}
		
		// Disparar
		if (Input.GetMouseButtonDown (0)) {
			if (controller.Health > 0) {
				weaponManager.Shoot ();
			} else {
				controller.Revive(true);
			}
		}

		// Cambiar armas - ¿hay una mejor manera de hacer esto?
		if (Input.GetKeyDown (KeyCode.Alpha1)) {
			weaponManager.SetSelectedWeapon(0);
		}
		if (Input.GetKeyDown (KeyCode.Alpha2)) {
			weaponManager.SetSelectedWeapon(1);
		}
		if (Input.GetKeyDown (KeyCode.Alpha3)) {
			weaponManager.SetSelectedWeapon(2);
		}
	}
}
