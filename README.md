# Interfaces Multimodales – Uso de componentes en Unity3D (Parte 2): Sensores

**Autor:** Martín José Marrero Quintans

El proyecto tiene dos escenas: **Sensores** (ejercicio 1) y **Personaje** (ejercicio 2).

---

## 1. App que muestra los sensores del móvil

**Script:** `SensoresUI.cs`, que escribe los valores en un único texto TextMeshPro.

Para cada sensor del nuevo Input System, el script:

- comprueba si existe con `X.current` (si no existe, muestra *no disponible*);
- lo activa en `Start` con `InputSystem.EnableDevice()` y lo desactiva en `OnDisable` con `InputSystem.DisableDevice()`;
- actualiza el texto cada 0,1 s.

Sensores mostrados: `Accelerometer`, `Gyroscope`, `GravitySensor`, `AttitudeSensor`, `LinearAccelerationSensor`, `MagneticFieldSensor`, `LightSensor`, `PressureSensor`, `ProximitySensor`, `HumiditySensor`, `AmbientTemperatureSensor` y `StepCounter`.

Para el podómetro, Android pide el permiso `ACTIVITY_RECOGNITION`: se declara en un `AndroidManifest.xml` propio (*Custom Main Manifest*) y se solicita en tiempo de ejecución con `Permission.RequestUserPermission`.

### Medidas



| Sensor | Exterior | Laboratorio |
|---|---|---|
| Accelerometer | (0,00, -0,63, -0,76) | (0,19, -0,69, -0,70) |
| Gyroscope (rad/s) | (0,17, 0,00, 0,05) | (-0,09, 0,11, -0,18) |
| GravitySensor | (-0,01, -0,64, -0,77) | (0,19, -0,70, -0,69) |
| AttitudeSensor (°) | (39,61, 359,01, 359,33) | (39,81, 26,46, 22,29) |
| LinearAcceleration | (0,01, 0,00, 0,00) | (-0,01, 0,01, 0,01) |
| MagneticField (µT) | (18,45, 9,15, -30,79) | (24,86, 2,83, -24,58) |
| Light (lux) | 120,1 | 4,9 |
| Pressure (hPa) | no disponible | no disponible |
| Proximity (cm) | 5,0 | 5,0 |
| Humidity (%) | no disponible | no disponible |
| Temperature (°C) | no disponible | no disponible |
| StepCounter (pasos) | 0 | 0 |

**Sensores que no tiene el móvil:** Pressure (presión), Humidity (humedad) y Temperature (temperatura ambiente).


![Sensores en el laboratorio](imagenes/laboratorio.jpg)
![Sensores en el jardín de la ESIT](imagenes/exterior.jpg)

---

## 2. Personaje controlado con los sensores

**Scripts:** `SensorCharacterController.cs` (personaje), `SeguirPersonaje.cs` (cámara) y `SueloCuadros.cs` (suelo de cuadros generado por código, para ver el desplazamiento). El personaje procede del paquete RFA.

### Animator

Los estados están en la raíz de la capa 0 y tienen estos nombres: `Idle`, `RunForward`, `RunBackward`, `RunLeft`, `RunRight`, `RunForwardLeft`, `RunForwardRight`, `Attack`, `Jump` y `Death`.

Hay tres parámetros **Trigger**: `Attack`, `Jump` y `Death`. Cada uno se conecta desde *Any State*, sin Exit Time y sin transición a sí mismo. `Attack` y `Jump` vuelven a `Idle` al acabar. Los estados de movimiento no tienen transiciones: el script cambia entre ellos con `Animator.CrossFade`.

### a) Mirar siempre al norte

- Se activan `Input.compass.enabled = true` e `Input.location.Start()`, porque `trueHeading` necesita la localización en marcha.
- La rotación del personaje en Y es `-(trueHeading + headingOffset)`. Así el personaje queda orientado al norte aunque el usuario gire sobre sí mismo.
- El giro es suave: `Quaternion.Slerp(rotación actual, objetivo, rotationSpeed · Δt)`.
- La pantalla se fuerza a `ScreenOrientation.LandscapeLeft`. El valor de `headingOffset` se ajustó con una app de brújula.
- Mientras solo gira, el personaje sigue en `Idle`.

### b) Movimiento según la inclinación

- `forward = -(z - zReposo)` y `side = x - xReposo`. Se invierte la z porque el eje del sensor es el del móvil y no el del personaje.
- Zona muerta: si `|valor| < 0,1` en un eje, ese eje vale 0.
- La velocidad es proporcional a la inclinación: `velocidad = maxSpeed · clamp(inclinación · tiltGain, 0, 1)`, con `maxSpeed = 3` y `tiltGain = 2`.
- El desplazamiento se hace en ejes locales (`Space.Self`), así que el personaje se mueve de lado sin dejar de mirar al norte.
- La animación se elige según los ejes: `RunForward`, `RunBackward`, `RunLeft`, `RunRight`, `RunForwardLeft` o `RunForwardRight`. Si no hay inclinación, `Idle`.
- **Calibración:** durante los primeros 1,5 s se toma como «plano» la postura en la que se sujeta el móvil, y la inclinación se mide desde ahí.

### c) Límite geográfico (GPS)

- La posición sale de `Input.location.lastData` (latitud y longitud).
- Con la primera lectura de GPS se fija una zona rectangular de ±20 m alrededor de esa posición.
- **Fuera de la zona:** se ignora el acelerómetro y el personaje pasa a `Idle`.
- Si sigue fuera más de 5 s (`deathAfterSeconds`), se lanza el trigger `Death`.
- **Al volver a la zona:** se reinicia el trigger y el personaje vuelve a `Idle`.

### d) Ataque y salto

- **Attack:** al tocar la pantalla (`Touchscreen.current.primaryTouch.press.wasPressedThisFrame`) se lanza el trigger `Attack`, con una espera de 0,5 s entre ataques.
- **Jump:** se filtra el acelerómetro con un paso bajo para estimar la gravedad. La aceleración restante se proyecta sobre la vertical. Si supera `jumpThreshold` (0,6 g), se lanza el trigger `Jump`, con una espera de 0,8 s.
- Ambas animaciones son de un solo disparo y vuelven al estado de movimiento al acabar.

### Prueba en el editor

Dado que los sensores del móvil con el que se probó esta app funcionan de forma deficiente, se añadió la posibilidad de probarla desde el ordenador. Sin móvil se puede probar con **W/A/S/D** (mover) y **clic izquierdo** (ataque).

[![Demostración del personaje controlado desde el PC](./imagenes/DemonstrationPC.gif)](./imagenes/DemonstracionPC.gif)

### Prueba en el dispositivo móvil

A la hora de probar en el móvil, las funciones programadas se ven extremadamente limitadas, pues el dispositivo no funciona correctamente, pues, en el momento de desarrollo, fue el único dispositivo móvil Android con el que fue posible realizar las pruebas, de forma que no se pudieron probar en su totalidad.

[![Demostración del personaje controlado desde el móvil](./imagenes/DemonstracionAN.gif)](./imagenes/DemonstracionAN.gif)
---

## Instalación y permisos

1. Instalar las APK en el móvil, permitiendo orígenes desconocidos.
2. Aceptar los permisos de **ubicación** (GPS y brújula) y de **actividad física** (podómetro).
3. Tener la ubicación del móvil activada.

**Active Input Handling = Both**: el enunciado combina el nuevo Input System (sensores y pantalla táctil) con `Input.compass` e `Input.location`, que son de la API clásica.
