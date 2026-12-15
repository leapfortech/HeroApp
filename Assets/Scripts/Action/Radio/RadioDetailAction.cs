using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Events;

using Leap.Core.Tools;
using Leap.Data.Collections;
using Leap.UI.Elements;
using Leap.UI.Page;
using Leap.UI.Dialog;
using Leap.UI.Extensions;

using Sirenix.OdinInspector;

public class RadioDetailAction : MonoBehaviour
{
    [Serializable]
    public class ImagesEvent : UnityEvent<List<Sprite>> { }
    [Serializable]
    public class RadioFullEvent : UnityEvent<RadioFull> { }

    [Space, Title("Details")]
    [SerializeField]
    Image imgCover = null;
    [SerializeField]
    Text txtTitle = null;
    [SerializeField]
    Text txtPlace = null;
    [SerializeField]
    Text txtDescription = null;
    [SerializeField]
    Text txtRadioTypes = null;
    [SerializeField]
    Text txtRadioLanguages = null;

    [Title("ScrollView")]
    [SerializeField]
    UnityEngine.UI.ScrollRect scrollRect;
    [SerializeField]
    RectTransform content = null;
    [SerializeField]
    float contentPadding = 160f;

    //[Title("List")]
    //[SerializeField]
    //ListScroller lstRadioType = null;
    //[SerializeField]
    //ListScroller lstRadioLanguage = null;

    [Title("Admin")]
    [SerializeField]
    RectTransform rtfAdmin = null;

    [Title("Values")]
    [SerializeField]
    ValueList vllCountry = null;
    [SerializeField]
    ValueList vllState = null;
    //[SerializeField]
    //ValueList vllCity = null;
    [SerializeField]
    ValueList vllRadioType = null;
    [SerializeField]
    ValueList vllRadioLanguage = null;

    [Title("Actions")]
    [SerializeField]
    Button btnRadio = null;
    [SerializeField]
    Button btnDelete = null;
    [SerializeField]
    Toggle tglFavorite = null;
    [SerializeField]
    ComboAdapter cmbPlaintType = null;

    [Title("Page")]
    [SerializeField]
    Page pagDetail;

    [Title("Events")]
    [SerializeField]
    UnityBoolEvent onFavoriteChanged = null;

    [SerializeField]
    RadioFullEvent onApplyUpdate = null;

    [SerializeField]
    UnityEvent onDeleted = null;

    RadioService radioService;

    long postId = -1;
    String url = null;
    float contentInitialHeight = 0.0f;
    RadioFull radioFull = null;

    RectTransform rtfTitle, rtfDescription, rtfRadioTypes, rtfRadioLanguages;

    private void Awake()
    {
        radioService = GetComponent<RadioService>();

        rtfTitle = (RectTransform)txtTitle.transform;
        rtfDescription = (RectTransform)txtDescription.transform;
        rtfRadioTypes = (RectTransform)txtRadioTypes.transform;
        rtfRadioLanguages = (RectTransform)txtRadioLanguages.transform;
    }

    private void Start()
    {       
        contentInitialHeight = content.sizeDelta.y
                               - txtTitle.TextHeight
                               - txtDescription.TextHeight
                               - txtRadioTypes.TextHeight //lstRadioType.GetComponent<RectTransform>().sizeDelta.y
                               - txtRadioLanguages.TextHeight
                               - rtfAdmin.sizeDelta.y;
        //- lstRadioLanguage.GetComponent<RectTransform>().sizeDelta.y;
        btnRadio?.AddAction(OpenRadio);
        btnDelete?.AddAction(Delete);
    }

    private void OpenRadio()
    {
        if (String.IsNullOrWhiteSpace(url) || !Uri.TryCreate(url, UriKind.Absolute, out Uri uri) || (uri.Scheme != Uri.UriSchemeHttp && uri.Scheme != Uri.UriSchemeHttps))
        {
            ChoiceDialog.Instance.Error("Enlace no disponible", "La URL de la radio no es válida o no está disponible.");
            return;
        }

        Application.OpenURL(url);
    }

    public void Display(long postId)
    {
        ScreenDialog.Instance.Display();
        radioService.GetFullByPostId(postId, StateManager.Instance.AppUser.Id);
    }

    public void ApplyFull(RadioFull radioFull)
    {
        this.radioFull = radioFull;

        postId = radioFull.PostId;
        url = radioFull.LinkFulls[0].Url;

        // Post
        txtTitle.TextValue = $"<line-height=70%>{(String.IsNullOrWhiteSpace(radioFull.Title) ? "Radio" : radioFull.Title)}";
        rtfTitle.sizeDelta = new Vector2(rtfTitle.sizeDelta.x, txtTitle.TextHeight);
        float deltaY = txtTitle.TextHeight;

        String country = radioFull.PostCountryId == -1 ? "" : vllCountry.FindRecordCellString(radioFull.PostCountryId, "Name");
        String state = radioFull.PostStateId == -1 ? "" : vllState.FindRecordCellString(radioFull.PostStateId, "Name");
        txtPlace.TextValue = country + (!String.IsNullOrWhiteSpace(country) && !String.IsNullOrWhiteSpace(state) ? ", " : "") + state;

        txtDescription.TextValue = String.IsNullOrWhiteSpace(radioFull.Description) ? "-" : radioFull.Description;
        rtfDescription.sizeDelta = new Vector2(rtfDescription.sizeDelta.x, txtDescription.TextHeight);
        deltaY += txtDescription.TextHeight;

        txtRadioTypes.TextValue = String.Empty;

        for (int i = 0; i < radioFull.RadioTypeFulls.Count; i++)
        {
            if (i > 0)
                txtRadioTypes.TextValue += ", ";

            txtRadioTypes.TextValue += vllRadioType.FindRecordCellString(radioFull.RadioTypeFulls[i].RadioTypeId, "Name");
        }

        txtRadioLanguages.TextValue = String.Empty;

        for (int i = 0; i < radioFull.RadioLanguageFulls.Count; i++)
        {
            if (i > 0)
                txtRadioLanguages.TextValue += ", ";

            txtRadioLanguages.TextValue += vllRadioLanguage.FindRecordCellString(radioFull.RadioLanguageFulls[i].LanguageId, "Name");
        }

        rtfRadioTypes.sizeDelta = new Vector2(rtfRadioTypes.sizeDelta.x, txtRadioTypes.TextHeight);
        deltaY += txtRadioTypes.TextHeight;
        rtfRadioLanguages.sizeDelta = new Vector2(rtfRadioLanguages.sizeDelta.x, txtRadioLanguages.TextHeight);
        deltaY += txtRadioLanguages.TextHeight;

        // Radio Type
        //lstRadioType.Clear();
        //for (int i = 0; i < radioFull.RadioTypeFulls.Count; i++)
        //{
        //ListScrollerValue value = new ListScrollerValue(lstRadioType.ListItem, true);
        //value.SetText(0, vllRadioType.FindRecordCellString(radioFull.RadioTypeFulls[i].RadioTypeId, "Name"));

        //lstRadioType.AddValue(value);
        //}
        //lstRadioType.ApplyValues();

        // Radio Language
        //lstRadioLanguage.Clear();
        //for (int i = 0; i < radioFull.RadioLanguageFulls.Count; i++)
        //{
        //ListScrollerValue value = new ListScrollerValue(lstRadioLanguage.ListItem, true);
        //value.SetText(0, vllRadioLanguage.FindRecordCellString(radioFull.RadioLanguageFulls[i].LanguageId, "Name"));

        //lstRadioLanguage.AddValue(value);
        //}
        //lstRadioLanguage.ApplyValues();

        //float lstHeight = 0.0f;
        //if (radioFull.RadioTypeFulls.Count > radioFull.RadioLanguageFulls.Count)
        //    lstHeight = radioFull.RadioTypeFulls.Count * lstRadioType.ListItem.GetComponent<RectTransform>().sizeDelta.y;
        //else
        //    lstHeight = radioFull.RadioLanguageFulls.Count * lstRadioLanguage.ListItem.GetComponent<RectTransform>().sizeDelta.y;

        //deltaY += lstHeight;

        //lstRadioType.GetComponent<RectTransform>().sizeDelta = new Vector2(lstRadioType.GetComponent<RectTransform>().sizeDelta.x, lstHeight);
        //lstRadioLanguage.GetComponent<RectTransform>().sizeDelta = new Vector2(lstRadioLanguage.GetComponent<RectTransform>().sizeDelta.x, lstHeight);

        if ((radioFull.ImageSprites != null) && (radioFull.ImageSprites.Count > 0))
            imgCover.Sprite = radioFull.ImageSprites[0];

        // Actions
        tglFavorite.Checked = radioFull.Favorite != 0;

        // Admin
        if (radioFull.AppUserId == StateManager.Instance.AppUser.Id)
        {
            rtfAdmin.gameObject.SetActive(true);
            deltaY += rtfAdmin.sizeDelta.y;
        }
        else
            rtfAdmin.gameObject.SetActive(false);

        RefreshContents(deltaY);

        PageManager.Instance.ChangePage(pagDetail);
    }

    public void ApplyUpdate()
    {
        onApplyUpdate.Invoke(radioFull);
    }

    // Favorite

    public void ApplyFavorite(bool check)
    {
        Favorite favorite = new Favorite(postId, StateManager.Instance.AppUser.Id);
        if (check)
            radioService.RegisterFavorite(favorite);
        else
            radioService.DeleteFavorite(favorite);
    }

    public void ApplyDetailFavorite()
    {
        onFavoriteChanged.Invoke(tglFavorite.Checked);
    }

    // Plaint

    public void DisplayPlaintTypes()
    {
        cmbPlaintType.Combo.Click();
    }

    public void ApplyPlaint()
    {
        ScreenDialog.Instance.Display();

        long plaintTypeId = cmbPlaintType.GetSelectedId();

        PostPlaint postPlaint = new PostPlaint(plaintTypeId, postId, StateManager.Instance.AppUser.Id);
        radioService.RegisterPostPlaint(postPlaint);
    }

    public void PlaintRegistered()
    {
        ChoiceDialog.Instance.Info("Reporte", "Reporte registrado exitosamente.");
    }

    //

    private void RefreshContents(float deltaY)
    {
        content.sizeDelta = new Vector2(content.sizeDelta.x, contentInitialHeight + deltaY + contentPadding);

        scrollRect.verticalNormalizedPosition = 1f;
    }

    // Delete
    private void Delete()
    {
        ChoiceDialog.Instance.Error("Eliminar publicación", "¿Estas seguro de eliminar la publicación?", DoDelete, null, "De acuerdo", "Regresar");
    }

    private void DoDelete()
    {
        ScreenDialog.Instance.Display();

        radioService.Delete(new PostModerationRequest(radioFull.PostId, radioFull.Id));
    }

    public void ApplyDelete(bool updated)
    {
        if (!updated)
        {
            ChoiceDialog.Instance.Error("Error", "No se pudo realizar la actualización.");
            return;
        }

        onDeleted.Invoke();
    }
}