using UnityEngine;

public class TitleManager : MonoBehaviour
{
    private bool requested = false;

    void Update()
    {
        if (requested) return;

        if (Input.GetMouseButtonDown(0))
        {
            requested = true;
            CurtainController.TransitionTo("TutorialScene", 0f);
        }
    }
}
