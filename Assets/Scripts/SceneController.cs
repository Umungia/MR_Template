using NUnit.Framework;
using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.XR.ARFoundation;
using UnityEngine.XR.ARSubsystems;
using UnityEngine.XR.Interaction.Toolkit.Interactors;

public class SceneController : MonoBehaviour
{
    [SerializeField] private InputActionReference _togglePlanesAction;
    [SerializeField] private InputActionReference _rightActivateAction;
    [SerializeField] private InputActionReference _leftActivateAction;
    [SerializeField] private XRRayInteractor _leftRayInteractor;
    [SerializeField] private GameObject _grabbableCube;
    [SerializeField] private Transform hand;
    [SerializeField] private GameObject _prefab;

    private ARPlaneManager _planeManager;
    private ARAnchorManager _anchorManager;
    private ARBoundingBoxManager _boundingBoxManager;
    private ARAnchor removedAnchorValue;

    private List<ARAnchor> _anchors = new();
    private int _visualizationMode = 0;
    private int _numPlanesAddedOccurred = 0;

    void Start()
    {
        Debug.Log("-> SceneController::Start()");
        _planeManager = GetComponent<ARPlaneManager>();
        if (_planeManager is null)
        {
            Debug.LogError("-> Can't find 'ARPlaneManager' :(  ");
        }
        _anchorManager = GetComponent<ARAnchorManager>();
        if(_anchorManager is null)
        {
            Debug.LogError("-> Can't find 'ARAnchorManager' :(");
        }
        _boundingBoxManager = GetComponent<ARBoundingBoxManager>();
        if(_boundingBoxManager is null)
        {
            Debug.LogError("-> Can't find 'BoundingBoxManager' :(");
        }

        _togglePlanesAction.action.performed += OnTogglePlanesAction;
        _planeManager.trackablesChanged.AddListener(OnPlanesChanged);
        _boundingBoxManager.trackablesChanged.AddListener(OnBoxesChanged);
        _anchorManager.trackablesChanged.AddListener(OnAnchorsChanged);
        _rightActivateAction.action.performed += OnRightActivateAction;
        _leftActivateAction.action.performed += OnLeftActivateAction;
    }

    private void OnAnchorsChanged(ARTrackablesChangedEventArgs<ARAnchor> obj)
        {
        foreach (var removedAnchor in obj.removed)
        {
            removedAnchorValue = removedAnchor.Value;
            _anchors.Remove(removedAnchorValue);

            if (removedAnchorValue != null && removedAnchorValue.gameObject != null)
            {
                Destroy(removedAnchorValue.gameObject);
            }

        }
    }

    private void OnLeftActivateAction(InputAction.CallbackContext context)
    {
        CheckIfRayHitsCollider();
    }

    private async void CheckIfRayHitsCollider()
    {
        if (_leftRayInteractor.TryGetCurrent3DRaycastHit(out RaycastHit hit))
        {
            Debug.Log("-> Hit detected! :) - name : " + hit.transform.name);
            Quaternion rotation = Quaternion.LookRotation(hit.normal, Vector3.up);

            GameObject instance = Instantiate(_prefab, hit.point, rotation);
            Pose hitPose = new Pose(hit.point, rotation);
            var result = await _anchorManager.TryAddAnchorAsync(hitPose);

            if (result.status.IsSuccess())
            {
                ARAnchor anchor = result.value;
                if (anchor != null)
                {
                    Debug.Log("-> CreateAnchoredObject() - anchor added! :)");
                    instance.transform.SetParent(anchor.transform);
                    _anchors.Add(anchor);
                }
                else
                {
                    Debug.LogError("-> CreateAnchoredObject() - anchor is null! :(");
                    Destroy(instance);
                }
            }

        }
        else
        {
            Debug.LogFormat("-> No hit detected! :(");
        }
    }
    private void OnRightActivateAction(InputAction.CallbackContext context)
    {
        SpawnGrabableCube();
    }

    private void SpawnGrabableCube()
    {
        Debug.Log("-> SceneController::SpawnGrabbableCube()");
        Vector3 spawnPosition;

        spawnPosition = hand.transform.position;
                
        Instantiate(_grabbableCube, spawnPosition, Quaternion.identity);
 
    }

    private void OnTogglePlanesAction(InputAction.CallbackContext obj) //Changes the visibility of the planes
    {
        _visualizationMode = (_visualizationMode + 1) % 3;
        SetVisualization(_visualizationMode);
    }

    private void SetVisualization(int mode)
    {
      switch (mode)
        {
          case 0: //Show AR Planes
                SetPlanesVisibility(true);
                SetBoundingBoxesVisibility(false);
                break;
          case 1: //Show Bounding Boxes
                SetPlanesVisibility(false);
                SetBoundingBoxesVisibility(true);
                break;
          case 2: //No Trackables Visualization
                SetPlanesVisibility(false);
                SetBoundingBoxesVisibility(false);
                break;
        }
    }

    private void SetPlanesVisibility(bool isVisible)
    {
        float fillAlpha = isVisible ? 0.3f : 0f;
        float lineAlpha = isVisible ? 1.0f : 0f;
        foreach (var plane in _planeManager.trackables)
        {
            SetTrackableAlpha(plane, fillAlpha, lineAlpha);
        }
    }

    private void SetBoundingBoxesVisibility(bool isVisible)
    {
        float fillAlpha = isVisible ? 0.3f : 0f;
        float lineAlpha = isVisible ? 1.0f : 0f;
        foreach (var box in _boundingBoxManager.trackables)
        {
            SetTrackableAlpha(box, fillAlpha, lineAlpha);
        }
    }

    private void SetTrackableAlpha(ARTrackable trackable, float fillAlpha, float lineAlpha)
    {
        MeshRenderer meshRenderer = trackable.GetComponentInChildren<MeshRenderer>();

        if (meshRenderer != null)
        {
            Color color = meshRenderer.material.color;
            color.a = fillAlpha;
            meshRenderer.material.color = color;
        }
        else
        {
            Debug.Log("-> Can't find 'meshRenderer' - on :" + trackable.trackableId);
        }

        LineRenderer lineRenderer = trackable.GetComponentInChildren<LineRenderer>();
        if (lineRenderer != null)
        {
            Color startColor = lineRenderer.startColor;
            Color endColor = lineRenderer.endColor;

            startColor.a = lineAlpha;
            endColor.a = lineAlpha;

            lineRenderer.startColor = startColor;
            lineRenderer.endColor = endColor;
        }
    }
    
    private void OnPlanesChanged(ARTrackablesChangedEventArgs<ARPlane> args)
    {
        if (args.added.Count > 0)
        {
            _numPlanesAddedOccurred++;

            foreach (var plane in _planeManager.trackables)
            {
               // PrintTrackableInfo(plane);
            }

            //    Debug.Log("-> Number of planes : " + _planeManager.trackables.count);
            //   Debug.Log("-> Num Planes Added Occurrer: " + _numPlanesAddedOccurred);
            SetVisualization(_visualizationMode);
        }
    }

    private void OnBoxesChanged(ARTrackablesChangedEventArgs<ARBoundingBox> args)
    {
        if (args.added.Count > 0)
        {

            foreach (var box in _boundingBoxManager.trackables)
            {
                PrintTrackableInfo(box);
            }

            Debug.Log("-> OnBoxesChanged() - Num boxes : " + _boundingBoxManager.trackables.count + ", _visualizationMode: " + _visualizationMode);
            SetVisualization(_visualizationMode);
        }
    }
    private void PrintTrackableInfo(ARTrackable trackable)
    {
        string classif = "";
        if(trackable is ARPlane plane)
        {
            classif = plane.classifications.ToString();
        }
        else if (trackable is ARBoundingBox boundingBox)
        {
            classif = boundingBox.classifications.ToString();
        }
        string log = $"ID: {trackable.trackableId}, ClassIf: {classif}";
        Debug.Log(log);
    }
    private void OnDestroy()
    {
        Debug.Log("-> SceneController::OnDestroy()");
        _togglePlanesAction.action.performed -= OnTogglePlanesAction;
        _planeManager.trackablesChanged.RemoveListener(OnPlanesChanged);
        _boundingBoxManager.trackablesChanged.RemoveListener(OnBoxesChanged);
        _anchorManager.trackablesChanged.RemoveListener(OnAnchorsChanged);
        _rightActivateAction.action.performed -= OnRightActivateAction;
        _leftActivateAction.action.performed -= OnLeftActivateAction;
    }
}