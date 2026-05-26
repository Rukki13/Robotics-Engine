using UnityEngine;
using UnityEngine.UI;

public class RobotSpeedSlider : MonoBehaviour
{
    public RobotConrigurationRoot selectedRobot;

    public Slider slider;
    // Start is called once before the first execution of Update after the MonoBehaviour is created
    void Start()
    {
        
    }

    // Update is called once per frame
    void Update()
    {
        if (selectedRobot == null) {
            selectedRobot = FindObjectOfType<RobotConrigurationRoot>();
            return;
        } 


            slider.SetValueWithoutNotify(selectedRobot.speedMultiplier);
    }

    public void OnSliderChange() {

        Cluster.main.StartCoroutine(Cluster.main.RealtimeCommand(new RealtimeControllCommand<float>(selectedRobot.Id, nameof(RobotConrigurationRoot.speedMultiplier), slider.value)));
    }
}
