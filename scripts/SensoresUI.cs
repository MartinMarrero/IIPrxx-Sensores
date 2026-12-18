using System;
using System.Text;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
#if UNITY_ANDROID && !UNITY_EDITOR
using UnityEngine.Android;
#endif

public class SensoresUI : MonoBehaviour
{
    [SerializeField] TMP_Text texto;

    readonly StringBuilder sb = new StringBuilder();
    float timer;

    void Start()
    {
#if UNITY_ANDROID && !UNITY_EDITOR
        if (!Permission.HasUserAuthorizedPermission("android.permission.ACTIVITY_RECOGNITION"))
            Permission.RequestUserPermission("android.permission.ACTIVITY_RECOGNITION");
#endif
        foreach (var d in Todos()) if (d != null && !d.enabled) InputSystem.EnableDevice(d);
    }

    void OnDisable()
    {
        foreach (var d in Todos()) if (d != null && d.enabled) InputSystem.DisableDevice(d);
    }

    InputDevice[] Todos() => new InputDevice[]
    {
        Accelerometer.current, UnityEngine.InputSystem.Gyroscope.current, GravitySensor.current,
        AttitudeSensor.current, LinearAccelerationSensor.current, MagneticFieldSensor.current,
        LightSensor.current, PressureSensor.current, ProximitySensor.current,
        HumiditySensor.current, AmbientTemperatureSensor.current, StepCounter.current
    };

    void Update()
    {
        timer += Time.unscaledDeltaTime;
        if (timer < 0.1f) return;
        timer = 0f;

        sb.Clear();
        Fila("Accelerometer", Accelerometer.current, () => V(Accelerometer.current.acceleration.ReadValue()));
        Fila("Gyroscope", UnityEngine.InputSystem.Gyroscope.current, () => V(UnityEngine.InputSystem.Gyroscope.current.angularVelocity.ReadValue()));
        Fila("GravitySensor", GravitySensor.current, () => V(GravitySensor.current.gravity.ReadValue()));
        Fila("AttitudeSensor", AttitudeSensor.current, () => V(AttitudeSensor.current.attitude.ReadValue().eulerAngles));
        Fila("LinearAcceleration", LinearAccelerationSensor.current, () => V(LinearAccelerationSensor.current.acceleration.ReadValue()));
        Fila("MagneticField (µT)", MagneticFieldSensor.current, () => V(MagneticFieldSensor.current.magneticField.ReadValue()));
        Fila("Light (lux)", LightSensor.current, () => LightSensor.current.lightLevel.ReadValue().ToString("F1"));
        Fila("Pressure (hPa)", PressureSensor.current, () => PressureSensor.current.atmosphericPressure.ReadValue().ToString("F2"));
        Fila("Proximity (cm)", ProximitySensor.current, () => ProximitySensor.current.distance.ReadValue().ToString("F1"));
        Fila("Humidity (%)", HumiditySensor.current, () => HumiditySensor.current.relativeHumidity.ReadValue().ToString("F1"));
        Fila("Temperature (°C)", AmbientTemperatureSensor.current, () => AmbientTemperatureSensor.current.ambientTemperature.ReadValue().ToString("F1"));
        Fila("StepCounter", StepCounter.current, () => StepCounter.current.stepCounter.ReadValue().ToString());

        if (texto != null) texto.text = sb.ToString();
    }

    void Fila(string nombre, InputDevice d, Func<string> leer)
    {
        sb.Append("<b>").Append(nombre).Append("</b>: ");
        sb.AppendLine(d == null ? "<color=#ff7777>no disponible</color>" : leer());
    }

    static string V(Vector3 v) => $"({v.x:F2}, {v.y:F2}, {v.z:F2})";
}