using System.Collections;
using System.Collections.Generic;
using UnityEngine;
[RequireComponent(typeof(EntityAnimator))]
public class EntityAI : MonoBehaviour {

	private const float AIUpdateRate = 0.1f;
	private const float targetDistance = 50;

	[SerializeField] private AIStrategy aiStrategy = AIStrategy.GuardPoint;
	[SerializeField] private float moveSpeed = 5;
	[SerializeField] private float attackDistance = 5;
	[SerializeField] private int health = 10;
	[SerializeField] private int attackDamage = 1;
	[SerializeField] private float timeBetweenShots = 2;
	[SerializeField] private string deadLayer = "";

	private EntityAnimator animator;
	private bool isMoving = false;
	private bool isDead = false;
	private bool movementOverride = false;
	private bool canSeePlayer = false;
	private float shootTimer;
	private bool isWandering = false;

	// Usar esto para inicialización
	void Start () {
		shootTimer = timeBetweenShots;
		animator = GetComponent<EntityAnimator>();
		StartCoroutine(UpdateAI());
	}

	void Update ()
	{
		if (isDead) return;

		// Controles de movimiento para estrategias
		switch (aiStrategy) {
		case AIStrategy.FollowPlayer:
			if (isWandering) { // move straight forward to wander in previously set direction
				transform.position += transform.forward * moveSpeed / 2 * Time.deltaTime;
			} else if (isMoving && !movementOverride && canSeePlayer) {
				// moverse hacia el destino objetivo previamente establecido
				transform.position = Vector3.MoveTowards (transform.position, transform.position + transform.forward, moveSpeed * Time.deltaTime);
			}
			break;
		case AIStrategy.GuardPoint:
			if (isWandering) {
				transform.LookAt (Camera.main.transform.position);
			}
			break;
		}

		// Incrementar temporizador de disparo
		if (isWandering) {
			shootTimer += Time.deltaTime;
			if (shootTimer >= timeBetweenShots) {
				isWandering = false;
			}
		}
	}

	public void DoRaycastHit ()
	{
		PlayerControls player;
		if (CanSeeEntity (out player)) {
			player.TakeDamage (attackDamage);
		} else {
			EntityAI ai;
			if (CanSeeEntity (out ai)) {
				ai.DamageEntity(attackDamage);
			}
		}
	}

	public void FireProjectile(GameObject prefab) {
		GameObject go = GameObject.Instantiate(prefab, transform.position + transform.forward + (transform.up * 0.5f), Quaternion.identity);
		go.transform.LookAt(Camera.main.transform.position);
		go.GetComponent<Projectile>().AddIgnoreObject(gameObject);
	}

	public void StopMovement() {
		movementOverride = true;
		isMoving = false;
	}

	public void ResumeMovement ()
	{
		movementOverride = false;
		// Prepararse para el movimiento de retraso de disparo
		shootTimer = 0;
		Invoke("StartWander", 0.1f); // invocamos esto de lo contrario perdemos el último cuadro de animación
	}

	private void StartWander ()
	{
		if (aiStrategy != AIStrategy.GuardPoint) {
			animator.SetAnimationSet ("MOVE");
			transform.eulerAngles = new Vector3 (transform.eulerAngles.x, Random.Range (0, 360), transform.eulerAngles.z);
		} else if (health > 0) {
			animator.SetAnimationSet ("IDLE");
		} else {
			animator.SetAnimationSet ("DEAD");
		}
		isWandering = true;
	}

	public void DamageEntity (int amount)
	{
		health -= amount;
		if (health <= 0) {
			isDead = true;
			animator.SetAnimationSet ("DEAD");
			animator.StopAnimationUpdateAfterCurrent = true;
			gameObject.layer = LayerMask.NameToLayer (deadLayer);
		} else {
			animator.SetAnimationSet("HIT");
		}
	}

	// Raycast para el jugador
	private bool CanSeeEntity (out PlayerControls entity) {
		GameObject go;
		if (EntityRaycast (out go)) {
			entity = go.GetComponent<PlayerControls> ();
			if (entity != null) {
				return true;
			}
		}
		entity = null;
		return false;
	}

	// Raycast para el enemigo
	private bool CanSeeEntity (out EntityAI entity) {
		GameObject go;
		if (EntityRaycast (out go)) {
			entity = go.GetComponent<EntityAI> ();
			if (entity != null) {
				return true;
			}
		}
		entity = null;
		return false;
	}

	// Raycast general para enemigos y jugador que devuelve un GameObject
	private bool EntityRaycast (out GameObject go)
	{
		go = null;
		RaycastHit hit;
		if (Physics.Raycast (transform.position + transform.up, transform.forward, out hit, Mathf.Infinity)) {
			if (hit.transform.gameObject.layer == gameObject.layer) {
				go = hit.transform.gameObject;
			}
			#if UNITY_EDITOR
			Debug.DrawLine (transform.position + transform.up, hit.point, Color.red, 0.2f);
			#endif
		}
		#if UNITY_EDITOR
		else {
			Debug.DrawLine (transform.position + transform.up, transform.position + transform.up + (transform.forward * 15), Color.red, 0.2f);
		}
		#endif

		return go != null;
	}
	
	private IEnumerator UpdateAI ()
	{
		yield return new WaitForSeconds (AIUpdateRate);
		if (!isDead) {
			if (!movementOverride && !isWandering) {

				Vector3 originalDir = transform.forward;
				Vector3 targetPos = Camera.main.transform.position;
				targetPos.y = transform.position.y;

				// Atacar al jugador si está dentro del rango, de lo contrario ver qué dice la estrategia de IA
				if (canSeePlayer && Vector3.Distance (transform.position, targetPos) < attackDistance) {
					AI_Attack (targetPos);
				} else {
					AI_Switch (targetPos);
				}

				if (!canSeePlayer) {
					// volver a la posición original
					transform.LookAt (originalDir);
				}
			}

			StartCoroutine (UpdateAI ());
		}
	}

	private void AI_Switch (Vector3 targetPos)
	{
		switch (aiStrategy) {
		case AIStrategy.GuardPoint:
			AI_Idle();
			break;
		case AIStrategy.FollowPlayer:
			AI_FollowPlayer(targetPos);
			break;
		}
	}

	private void AI_Idle () {
		animator.SetAnimationSet ("IDLE");
		AI_LookForPlayer();
	}

	private void AI_FollowPlayer (Vector3 targetPos)
	{
		// Raycast alrededor para ver si podemos encontrar al jugador
		if (!canSeePlayer) {
			AI_LookForPlayer();
		}

		if (canSeePlayer) { // Mover hacia un jugador encontrado
			if (Vector3.Distance (transform.position, targetPos) < targetDistance) {
				transform.LookAt (targetPos);
				animator.SetAnimationSet ("MOVE");
				isMoving = true;
				canSeePlayer = true;
			} else { // demasiado lejos - permanecer inactivo
				AI_Idle();
			}
		}
	}

	private void AI_Attack(Vector3 targetPos) {

		PlayerControls p; // Raycast adelante para ver si podemos disparar
		if (CanSeeEntity (out p)) {
			transform.LookAt (targetPos);
			animator.SetAnimationSet ("ATTACK");
			isMoving = false;
			canSeePlayer = true;
		} else if (canSeePlayer) { // no podemos disparar, volver al inicio de la IA
			AI_Switch(targetPos);
		}
	}

	// Raycast hacia el jugador para ver si está en línea de visión y comenzar a atacar
	private void AI_LookForPlayer ()
	{
		// No buscar si está fuera del rango
		if (Vector3.Distance (transform.position, Camera.main.transform.position) > targetDistance) {
			canSeePlayer = false;
			return;
		}

		PlayerControls p;
		for (int i = 0; i < 360; i += 10) {
			Vector3 point = Camera.main.transform.position + (Vector3.down * 1.15f);
			transform.LookAt (point);
			canSeePlayer = CanSeeEntity (out p);
			if (canSeePlayer) {
				return;
			}
		}
	}

	private enum AIStrategy {
		GuardPoint,
		FollowPlayer
	}
}
