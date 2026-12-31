using UnityEngine;

public class ChangemotorSpeed : MonoBehaviour
{


    public float myMotorSpeed;

    // Start is called once before the first execution of Update after the MonoBehaviour is created
    void Start()
    {
        //this creates a new joint motor
        JointMotor2D newMotor = new JointMotor2D();

        //now we change the speed of this new motor
        newMotor.motorSpeed = myMotorSpeed; //f refers to a float (decimal number)
        newMotor.maxMotorTorque = 10000f; //if we don't set this, the maximum torque is 0 by default and the new motor will not move the object

        //replacing the old joint motor with the new one we created above
        GetComponent<HingeJoint2D>().motor = newMotor;

    }

    // Update is called once per frame
    void Update()
    {
        
    }
}
