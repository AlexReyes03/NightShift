using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.Interactors;

public class HideHandOnGrab : MonoBehaviour
{
    public GameObject handModel;
    public XRBaseInteractor interactor;

    private void Awake()
    {
        interactor.selectEntered.AddListener(OnGrab);
        interactor.selectExited.AddListener(OnRelease);
    }

    private void OnGrab(SelectEnterEventArgs args)
    {
        if (handModel != null) handModel.SetActive(false);
    }

    private void OnRelease(SelectExitEventArgs args)
    {
        if (handModel != null) handModel.SetActive(true);
    }
}
