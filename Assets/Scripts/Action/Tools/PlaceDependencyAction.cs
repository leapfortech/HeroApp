using System;
using System.Collections.Generic;
using UnityEngine;

using Leap.Core.Tools;
using Leap.Data.Mapper;
using Leap.UI.Extensions;

using Sirenix.OdinInspector;

public class PlaceDependencyAction : MonoBehaviour
{
    [Title("Element")]
    [SerializeField]
    ComboAdapter cmbCountry = null;

    [SerializeField]
    ComboAdapter cmbState = null;

    [SerializeField]
    ComboAdapter cmbCity = null;

    [Title("Element")]
    [SerializeField]
    DataMapper dtmState = null;
    [SerializeField]
    DataMapper dtmCity = null;

    [Title("Events")]
    [SerializeField]
    UnityBoolEvent onStateActivated = null;
    [SerializeField]
    UnityBoolEvent onCityActivated = null;

    bool initialized = false;

    public void Initialize()
    {
        if (initialized)
            return;

        cmbCountry.gameObject.SetActive(true);
        cmbState.gameObject.SetActive(false);

        if (cmbCity != null)
            cmbCity.gameObject.SetActive(false);

        initialized = true;
    }

    public void Clear()
    {
        if (cmbCountry != null)
            cmbCountry.Clear();

        if (cmbState != null)
        {
            cmbState.Clear();
            cmbState.gameObject.SetActive(false);
        }

        if (cmbCity != null)
        {
            cmbCity.Clear();
            cmbCity.gameObject.SetActive(false);
        }

        if (dtmState != null)
            dtmState.ClearRecords();

        if (dtmCity != null)
            dtmCity.ClearRecords();
    }

    public void RefreshCountry()
    {
        Initialize();
        
        dtmState.ClearRecords();

        if (dtmCity != null)
            dtmCity.ClearRecords();

        long countryId = cmbCountry.GetSelectedId();

        ActivateState(StateManager.Instance.HasState(countryId));
        
        if (cmbCity != null)
            ActivateCity(StateManager.Instance.HasCity(countryId));
    }

    public void RefreshState()
    {
        Initialize();

        long countryId = cmbCountry.GetSelectedId();

        if (StateManager.Instance.HasCity(countryId) && cmbState.GetSelectedId() != -1)
            ActivateCity(true);
        else
            ActivateCity(false);
    }

    private void ActivateState(bool active)
    {
        cmbState.gameObject.SetActive(active);

        onStateActivated.Invoke(active);
    }

    private void ActivateCity(bool active)
    {
        cmbCity.gameObject.SetActive(active);

        onCityActivated.Invoke(active);
    }
}
