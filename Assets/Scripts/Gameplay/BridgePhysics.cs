using UnityEngine;

public class bridge_stabilizer : MonoBehaviour
{
    // Increase spring_force to make the bridge snap back faster.
    public float spring_force = 30f;
    private Rigidbody2D bridge_rb;

    void Start()
    {
        bridge_rb = GetComponent<Rigidbody2D>();

        Collider2D[] cols = GetComponents<Collider2D>();
        if (cols.Length > 0)
        {
            PlatformEffector2D effector = GetComponent<PlatformEffector2D>();
            if (effector == null) effector = gameObject.AddComponent<PlatformEffector2D>();
            effector.useOneWay = true;
            effector.surfaceArc = 170f;
            foreach (var c in cols) c.usedByEffector = true;
        }
    }

    void FixedUpdate()
    {
        // Get the current rotation of the plank.
        float current_angle = transform.localEulerAngles.z;

        // Convert the 0-360 range to -180 to 180 so the physics knows which way is "up".
        if (current_angle > 180)
        {
            current_angle -= 360;
        }

        // Apply torque in the opposite direction of the bend to push it back to 0.
        bridge_rb.AddTorque(-current_angle * spring_force);
    }
}