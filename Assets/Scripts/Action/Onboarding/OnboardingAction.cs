using System;
using UnityEngine;
using UnityEngine.Events;

using Leap.UI.Elements;
using Leap.UI.Page;
using Leap.UI.Dialog;
using Leap.Data.Mapper;
using Leap.Graphics.Tools;
using Leap.Data.Collections;

using Sirenix.OdinInspector;

public class OnboardingAction : MonoBehaviour
{
    [Title("Elements")]
    [SerializeField]
    ElementValue[] elementValues = null;

    [Space, SerializeField]
    Text[] txtAliass = null;

    [Space, SerializeField]
    Text txtName = null;
    [SerializeField]
    Text txtInterestCountry = null;
    [SerializeField]
    Text txtCurrentCountry = null;
    [SerializeField]
    Text txtDone = null;

    [Space, SerializeField]
    Image imgPortrait = null;
    [SerializeField]
    Image imgPortraitDone = null;

    [Title("Data")]
    [SerializeField]
    DataMapper dtmIdentity = null;
    [SerializeField]
    DataMapper dtmObdInterestLocality = null;
    [SerializeField]
    DataMapper dtmObdCurrentLocality = null;

    [SerializeField]
    ValueList vllCountry = null;

    [Title("Action")]
    [SerializeField]
    Button btnRegister = null;
    [SerializeField]
    Button btnExit = null;

    [Title("Page")]
    //[SerializeField]
    //Page pagStart = null;
    [SerializeField]
    Page pagInterestLocality = null;

    [SerializeField]
    Page pagDone = null;

    [SerializeField]
    Page pagExit = null;

    [Title("Messages")]
    [SerializeField, TextArea(2, 4)]
    String exitMessage = "Si sales ahora no se guardara tu perfil, recuerda que puedes hacerlo luego si lo deseas desde el menú.";

    //[SerializeField, TextArea(2, 4)]
    //String emptyMessage = "No has ingresado ninguna información.";

    [SerializeField, TextArea(2, 4)]
    String minorError = "No se permite el registro de menores de edad.";

    AccessService accessService = null;
    
    Identity identity = null;
    Locality interestLocality = null;
    Locality currentLocality = null;
    String portrait = null;
    bool hasLocality = false;

    private void Awake()
    {
        accessService = GetComponent<AccessService>();
    }

    private void Start()
    {
        btnRegister?.AddAction(Register);
        btnExit?.AddAction(Exit);
    }

    public void Clear()
    {
        imgPortrait.ClearValue();
        dtmIdentity.ClearElements();
        dtmObdInterestLocality.ClearElements();
        dtmObdCurrentLocality.ClearElements();
    }

    public void Exit()
    {
        ChoiceDialog.Instance.Warning("¿Lo quieres hacer luego?", exitMessage, ChangeExitPage, null, "Si, deseo salir", "Continuar con perfil");
    }

    public void NextPage()
    {
        hasLocality = StateManager.Instance.InterestLocality != null && StateManager.Instance.InterestLocality.CountryId != -1L;

        if (!hasLocality)
            PageManager.Instance.ChangePage(pagInterestLocality);
        else
            Register();
    }

    public void DisplayAlias()
    {
        for (int i = 0; i < txtAliass.Length; i++)
            txtAliass[i].TextValue = StateManager.Instance.AppUser.Alias;
    }

    private void Register()
    {
        if (!hasLocality && !ElementHelper.Validate(elementValues))
            return;

        ScreenDialog.Instance.Display();
        
        DateTime sqlMinDate = new DateTime(1753, 1, 1);
        long appUserId = StateManager.Instance.AppUser.Id;

        identity = dtmIdentity.BuildClass<Identity>();

        if (!hasLocality)
        {
            interestLocality = dtmObdInterestLocality.BuildClass<Locality>();
            currentLocality = dtmObdCurrentLocality.BuildClass<Locality>();

            interestLocality.AppUserId = appUserId;
            interestLocality.LocalityType = 1;

            currentLocality.AppUserId = appUserId;
            currentLocality.LocalityType = 2;
        }

        if (identity.BirthDate == new DateTime(0001, 1, 1))
        {
            identity.BirthDate = sqlMinDate;
        }
        else
        {
            if (CalculateAge(identity.BirthDate) < 18)
            {
                ChoiceDialog.Instance.Error("Error de fecha", minorError);
                return;
            }
        }

        portrait = imgPortrait.Sprite != null ? imgPortrait.Sprite.ToStrBase64(ImageType.JPG) : "";

        if (portrait == "")
            portrait = null;

        //bool isPersonalEmpty = String.IsNullOrEmpty(identity.FirstName1) &&
        //                       String.IsNullOrEmpty(identity.FirstName2) &&
        //                       String.IsNullOrEmpty(identity.LastName1) &&
        //                       String.IsNullOrEmpty(identity.LastName2) &&
        //                       identity.GenderId == -1 &&
        //                       identity.BirthDate == sqlMinDate &&
        //                       identity.BirthCountryId == -1 &&
        //                       identity.BirthStateId == -1 &&
        //                       identity.BirthCityId == -1;

        //if (isPersonalEmpty && isAddressEmpty)
        //{
        //    ChoiceDialog.Instance.Error("¿Lo quieres hacer luego?", emptyMessage, ChangeExitPage, () => PageManager.Instance.ChangePage(pagStart), "Sí, deseo salir", "Continuar con perfil");
        //    return;
        //}

        accessService.Onboarding(new OnboardingRequest(appUserId, identity, hasLocality ? null : new LocalityRequest(interestLocality, currentLocality), portrait));
    }

    public void ApplyOnboarding(OnboardingResponse obdResponse)
    {       
        identity.Id = obdResponse.IdentityId;

        StateManager.Instance.UpdateOption(0, 2);
        StateManager.Instance.Identity = identity;

        if (!hasLocality && obdResponse.LocalityResponse != null)
        {
            interestLocality.Id = obdResponse.LocalityResponse.InterestLocalityId;
            interestLocality.Status = 1;

            currentLocality.Id = obdResponse.LocalityResponse.CurrentLocalityId;
            currentLocality.Status = 1;

            StateManager.Instance.InterestLocality = interestLocality;
            StateManager.Instance.CurrentLocality = currentLocality;
        }

        // Locality Default
        //if (obdResponse.LocalityResponse != null)
        //{
            // WIP RM
            //Locality interestLocality = new Locality(obdResponse.LocalityResponse.InterestLocalityId, StateManager.Instance.AppUser.Id, 1,
            //                                         identity.BirthCountryId, identity.BirthStateId, identity.BirthCityId, 1);

            //Locality currentLocality = new Locality(obdResponse.LocalityResponse.CurrentLocalityId, StateManager.Instance.AppUser.Id, 2,
            //                                        address.CountryId, address.StateId, address.CityId, 1);

            //StateManager.Instance.InterestLocality = interestLocality;
            //StateManager.Instance.CurrentLocality = currentLocality;
        //}

        if (portrait != null)
            StateManager.Instance.Portrait = portrait.CreateSprite("Portrait");
        else
            StateManager.Instance.Portrait = null;

        bool isNameEmpty = String.IsNullOrEmpty(identity.FirstName1) &&
                           String.IsNullOrEmpty(identity.LastName1);

        txtName.TextValue = isNameEmpty ? "Sin nombre" : identity.FirstName1 + " " + identity.LastName1;

        txtInterestCountry.TextValue = "De " + vllCountry.FindRecordCellString(StateManager.Instance.InterestLocality.CountryId, "Name");
        txtCurrentCountry.TextValue = "Vive en " + vllCountry.FindRecordCellString(StateManager.Instance.CurrentLocality.CountryId, "Name");

        txtDone.TextValue = isNameEmpty ? "¡Listo!" : "¡Listo " + identity.FirstName1 + "!";

        if (portrait != null)
            imgPortraitDone.Sprite = portrait.CreateSprite("Portrait");

        Clear();
        PageManager.Instance.ChangePage(pagDone);
    }

    public void ChangeExitPage()
    {
        Clear();
        PageManager.Instance.ChangePage(pagExit);
    }

    public int CalculateAge(DateTime birthDate)
    {
        int age = DateTime.Today.Year - birthDate.Year;

        if (DateTime.Today.Month < birthDate.Month)
            --age;
        else if (DateTime.Today.Month == birthDate.Month && DateTime.Today.Day < birthDate.Day)
            --age;
        return age;
    }
}
