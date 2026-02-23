# Código Propio — Sistema de Pickups

Este documento explica el razonamiento, la estructura y los pasos seguidos para crear el sistema de recogida de objetos (pickups) en el proyecto Unity-Doom.

---

## ¿Por qué se creó este sistema?

En el juego original Doom, el jugador puede recoger objetos del suelo (botiquines, armadura, munición y armas) simplemente caminando sobre ellos. Para reproducir este comportamiento en Unity se necesitaba un sistema que:

1. Detectara el contacto del jugador con un objeto recogible.
2. Aplicara el efecto correcto según el tipo de objeto (salud, armadura o munición/arma).
3. Reprodujera el sonido de recogida.
4. Eliminara el objeto del mundo una vez recogido para que no pueda volver a tomarse.

El sistema se divide en tres scripts independientes con responsabilidades claras: `Pickup.cs`, `DestroyItem.cs` y la lógica de manejo dentro de `PlayerControls.cs`.

---

## Archivos involucrados

| Archivo | Propósito |
|---|---|
| `Assets/DoomGame/Scripts/Pickup.cs` | Define los datos del objeto recogible y ejecuta la acción de recogida |
| `Assets/DoomGame/Scripts/DestroyItem.cs` | Destruye un GameObject de forma inmediata o tras un retardo |
| `Assets/DoomGame/Scripts/PlayerControls.cs` | Detecta la colisión con el pickup y aplica su efecto al jugador |
| `Assets/DoomLoader/Scripts/SoundLoader.cs` | Carga sonidos desde el archivo WAD para reproducirlos |

---

## Pasos para crear los archivos de pickup

### Paso 1 — Crear `DestroyItem.cs`

Este script auxiliar se crea primero porque `Pickup.cs` depende de él para destruir el objeto de audio temporal después de que termine el sonido.

```csharp
public class DestroyItem : MonoBehaviour {
    public void DestroyObject () {
        GameObject.DestroyImmediate(gameObject);
    }
    public void DestroyObject(float timer) {
        Invoke("DestroyObject", timer);
    }
}
```

**Por qué existe esta clase:** Unity no permite destruir un `AudioSource` mientras aún está reproduciendo un sonido, porque el clip se detendría al instante. Se crea un `GameObject` temporal solo para reproducir el audio, y `DestroyItem` se encarga de eliminarlo automáticamente cuando el clip ha terminado, usando la duración del propio `AudioClip` como retardo.

---

### Paso 2 — Crear `Pickup.cs`

Este script se adjunta a cada objeto recogible de la escena. Define qué tipo de beneficio otorga y cómo se reproduce el sonido al ser recogido.

#### Campos públicos del componente

```csharp
public PickupType pickupType;  // Tipo de pickup: Salud, Armadura o Munición
public string target;          // Nombre del arma a la que pertenece la munición
public int strength;           // Cantidad que se añade (vida, armadura o munición)
public int maxVal;             // Valor máximo que no debe superarse (-1 = sin límite)
public bool toggle;            // Si es true, también otorga el arma si el jugador no la tiene
public string pickupSound;     // Nombre del sonido WAD a reproducir ("DSITEMUP" por defecto)
```

**Por qué se definen así:** Cada pickup en Doom tiene propiedades distintas. Separar el tipo, la cantidad y el máximo en campos independientes permite reutilizar un único componente para todos los objetos recogibles sin duplicar código.

#### `void Start()`

```csharp
void Start () {
    pickupClip = SoundLoader.LoadSound(pickupSound);
}
```

**Por qué se carga en `Start`:** El sonido se carga una sola vez al iniciar la escena en lugar de en el momento de la recogida. Esto evita un pico de procesamiento cuando el jugador toca el objeto y garantiza que el clip esté listo en memoria.

#### `void DoPickup()`

```csharp
public void DoPickup() {
    GameObject go = new GameObject("AudioPlayer");
    go.AddComponent<AudioSource>().PlayOneShot(pickupClip);
    go.AddComponent<DestroyItem>().DestroyObject(pickupClip.length);
    Destroy(gameObject);
}
```

**Por qué se crea un GameObject temporal para el audio:** Si se destruyera el GameObject del pickup directamente, el `AudioSource` que está en él también se destruiría y el sonido se cortaría. La solución es crear un nuevo objeto vacío, añadirle un `AudioSource` y reproducir el clip en él. Una vez que el sonido termina (pasados `pickupClip.length` segundos), `DestroyItem` elimina ese objeto temporal.

**Por qué se llama `Destroy(gameObject)`:** El objeto del pickup (el ítem visible en el suelo) debe desaparecer del mundo en el instante en que el jugador lo toma. Esto reproduce el comportamiento original de Doom e impide que el jugador lo recoja varias veces.

#### `enum PickupType`

```csharp
public enum PickupType {
    Health,
    Armour,
    Ammo
}
```

**Por qué usar un enum:** Limita los tipos posibles a valores conocidos y hace el código más legible que usar cadenas de texto o números mágicos.

#### `PickupEditor` (editor personalizado)

```csharp
[CustomEditor(typeof(Pickup))]
public class PickupEditor : Editor { ... }
```

**Por qué existe este editor:** El Inspector de Unity mostraría todos los campos siempre, aunque no sean relevantes para el tipo seleccionado. Con el editor personalizado, solo se muestran los campos que aplican al `PickupType` elegido (p. ej., el campo "Weapon" solo aparece cuando el tipo es `Ammo`). Esto reduce errores de configuración en el editor.

---

### Paso 3 — Conectar el pickup con `PlayerControls.cs`

El jugador detecta los pickups mediante un `Trigger` de física de Unity.

#### `OnTriggerEnter`

```csharp
void OnTriggerEnter (Collider coll) {
    if (pickupLayer.Contains(coll.gameObject.layer)) {
        Pickup p = coll.GetComponent<Pickup>();
        HandlePickup(p);
    }
}
```

**Por qué usar `OnTriggerEnter` y no `OnCollisionEnter`:** Los pickups tienen un collider de tipo trigger (sin física sólida), para que el jugador pueda atravesarlos físicamente mientras aún activan la recogida al entrar en contacto. Con `OnCollisionEnter` el jugador choca contra el objeto en lugar de caminarlo.

**Por qué filtrar por `pickupLayer`:** El jugador interactúa con muchos objetos de la escena. Usar una `LayerMask` dedicada a pickups hace que el método solo se ejecute para los objetos que realmente son recogibles, evitando procesamiento innecesario.

#### `HandlePickup`

```csharp
private void HandlePickup (Pickup p) {
    switch (p.pickupType) {
    case Pickup.PickupType.Health:
        if (AddPickupValue(p.strength, p.maxVal, ref health)) {
            p.DoPickup();
            faceManager.UpdateFace(health);
        }
        break;
    case Pickup.PickupType.Armour:
        if (AddPickupValue(p.strength, p.maxVal, ref armour)) {
            p.DoPickup();
        }
        break;
    case Pickup.PickupType.Ammo:
        // Obtener la munición actual, añadir la cantidad y actualizar el arma
        ...
        p.DoPickup();
        break;
    }
    UpdateGUIStats();
}
```

**Por qué comprobar si `AddPickupValue` devuelve `true` antes de llamar a `DoPickup`:** Si el jugador ya tiene el máximo de salud o armadura, el objeto no debe recogerse ni destruirse. En Doom, si ya tienes 100 de salud no puedes recoger un botiquín. La función `AddPickupValue` devuelve `false` cuando el valor ya está en su máximo, evitando así la recogida.

**Por qué se llama a `UpdateGUIStats()` al final:** Después de cualquier tipo de recogida, los contadores de salud, armadura y munición en la interfaz gráfica deben reflejar los nuevos valores. Centralizar esta llamada al final de `HandlePickup` evita tener que llamarla en cada caso del `switch`.

#### `AddPickupValue`

```csharp
private bool AddPickupValue (int addVal, int maxVal, ref int outVal) {
    if (outVal < maxVal) {
        if (maxVal - addVal < outVal) {
            outVal = maxVal;
        } else {
            outVal += addVal;
        }
        return true;
    }
    return false;
}
```

**Por qué existe esta función separada:** La lógica de "añadir un valor sin superar el máximo" es idéntica para la salud y la armadura. Extraerla a una función privada elimina la duplicación de código y facilita su mantenimiento.

**Por qué se usa `ref`:** El parámetro `ref` permite que la función modifique directamente la variable `health` o `armour` del jugador sin necesidad de devolver el nuevo valor y asignarlo manualmente en el sitio de llamada.

---

## Flujo completo de una recogida

```
Jugador entra en el trigger del objeto
        │
        ▼
OnTriggerEnter → comprueba la layer del objeto
        │
        ▼
HandlePickup → determina el tipo (Health / Armour / Ammo)
        │
        ▼
AddPickupValue → comprueba si el jugador puede recogerlo
        │
   ┌────┴────┐
  NO        SÍ
   │         │
   │         ▼
   │    p.DoPickup()
   │         │
   │    Crea AudioPlayer temporal
   │    Reproduce pickupClip
   │    DestroyItem destruye AudioPlayer tras clip.length segundos
   │    Destroy(gameObject) → elimina el pickup del mundo
   │         │
   └────► UpdateGUIStats() → actualiza la HUD
```

---

## Resumen de decisiones de diseño

| Decisión | Razón                                                                                                             |
|---|-------------------------------------------------------------------------------------------------------------------|
| Destruir el pickup al tomarlo | Evita que pueda recogerse más de una vez (ya que en la primera version me olvide), igual que en el juego original |
| GameObject temporal para el audio | Permite que el sonido se complete aunque el objeto del pickup ya no exista                                        |
| `OnTriggerEnter` con LayerMask | Detecta la colisión sin bloquear el movimiento y filtra solo objetos recogibles                                   |
| Comprobar el máximo antes de recoger | Fidelidad con Doom: no se puede recoger un ítem si ya se tiene el máximo                                          |
| Editor personalizado (`PickupEditor`) | Muestra únicamente los campos relevantes según el tipo, reduciendo errores de configuración                       |
| `AddPickupValue` como función reutilizable | Evita duplicar la misma lógica para salud y armadura                                                              |

