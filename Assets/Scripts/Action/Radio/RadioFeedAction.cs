using System;
using System.Collections;
using UnityEngine;
using UnityEngine.Events;

using Leap.Core.Tools;
using Leap.Graphics.Tools;
using Leap.Data.Collections;
using Leap.UI.Elements;
using Leap.UI.Page;
using Leap.UI.Dialog;
using Leap.UI.Extensions;

using Sirenix.OdinInspector;

public class RadioFeedAction : MonoBehaviour
{
    [Space]
    [Title("Feed")]
    [SerializeField]
    ToggleGroup tggFavorite = null;
    [SerializeField]
    int feedCount = 20;
    [SerializeField]
    LoopScroller loopFeed = null;
    [SerializeField]
    GameObject gobEmptyFeed;
    [SerializeField]
    GameObject gobEmptyFavorite;
    [SerializeField]
    float smoothReload = 1f;

    [Title("Locality")]
    [SerializeField]
    Text lblLocality = null;
    [SerializeField]
    Text txtLocality = null;
    [SerializeField]
    Image imgSelect = null;
    [SerializeField]
    Button btnLocality = null;
    [Space, SerializeField]
    ComboAdapter cmbLocalCountry = null;
    [SerializeField]
    ComboAdapter cmbLocalState = null;

    [Title("Data")]
    [SerializeField]
    ValueList vllCountry = null;
    [SerializeField]
    ValueList vllState = null;

    [Title("Errors")]
    [SerializeField]
    Page pagMenu = null;
    [SerializeField]
    [PropertySpace(4f, 0f), TextArea(2, 5)]
    String timeoutError = "La petición excedió el tiempo de espera.\nRevisa tu conexión a Internet.\n¿Deseas intentar cargar de nuevo?";

    [Title("Debug")]
    [SerializeField]
    Text txtDebug = null;
    [SerializeField]
    RectTransform trfOverlay = null;

    [Title("Event")]
    [SerializeField]
    UnityLongEvent onValueSelected = null;

    RadioService radioService;
    int selectedIdx = -1;
    readonly RadioFeed emptyRadioFeed = new RadioFeed();

    public bool MustReset { get; set; } = true;
    private bool resetting = false;

    private void Awake()
    {
        radioService = GetComponent<RadioService>();
    }

    private void Start()
    {
        btnLocality?.AddAction(DisplayLocalityMenu);
    }

    public void CreateLoopFeed()
    {
        int valueCount = feedCount * 4;

        valueDates = new String[valueCount];

        loopFeed.ClearValues();
        for (int k = 0; k < valueCount; k++)
        {
            LoopScrollerValue loopValue = new LoopScrollerValue(loopFeed.LoopItems[0].LoopItem, null);
            UpdateValue(emptyRadioFeed, loopValue);
            loopFeed.AddValue(loopValue);

            valueDates[k] = "--:--:--:---- : -1";
        }
        loopFeed.ApplyValues();
    }

    public void ResetPosts(bool force)
    {
        if (tggFavorite != null)
        {
            if (tggFavorite.Value == null)
                SetAppUserFavorite();

            if (favoriteAppUserId == -1)
            {
                lblLocality.TextValue = "Radios de tu tierra en";
                txtLocality.TextValue = GetLocalityName(false);
                btnLocality.gameObject.SetActive(true);
                imgSelect.gameObject.SetActive(true);
            }
            else
            {
                lblLocality.TextValue = "Radios favoritas de";
                txtLocality.TextValue = "Todas las localidades";
                btnLocality.gameObject.SetActive(false);
                imgSelect.gameObject.SetActive(false);
            }
        }

        if (!MustReset && !force)
            return;

        UpdateOverlay(0);

        gobEmptyFeed.SetActive(false);
        if (gobEmptyFavorite != null)
            gobEmptyFavorite.SetActive(false);

        resetting = true;
        GetPosts(0, new RadioUserData(-1, DateTime.UtcNow), 2);

        MustReset = false;
    }

    private String GetLocalityName(bool menu)
    {
        if ((isLocal && !menu) || (!isLocal && menu))
            return localStateId == -1L ? vllCountry.FindRecordCellString(localCountryId, 0) : vllState.FindRecordCellString(localStateId, 1);

        return StateManager.Instance.InterestLocality.StateId == -1L ? vllCountry.FindRecordCellString(StateManager.Instance.InterestLocality.CountryId, 0)
                                                                     : vllState.FindRecordCellString(StateManager.Instance.InterestLocality.StateId, 1);
    }

    bool isLocal = false;
    long localCountryId = -1L;
    long localStateId = -1L;

    public void ResetLocal()
    {
        isLocal = false;
        localCountryId = -1L;
        localStateId = -1L;
    }

    public void DisplayLocalityMenu()
    {
        if (!isLocal)
        {
            if (localCountryId != -1L)
                ChoiceDialog.Instance.Message(3, FeedHelper.LocalityTitle, new String[] { FeedHelper.LocalTitle, GetLocalityName(true) }, new Sprite[] { FeedHelper.Instance.LocalIcon }, new UnityAction[] { ResetLocalPosts, ChangeLocalCountry, null });
            else
                ChangeLocalCountry();
        }
        else
            ChoiceDialog.Instance.Message(3, FeedHelper.LocalityTitle, new String[] { FeedHelper.InterestTitle, GetLocalityName(true) }, new Sprite[] { FeedHelper.Instance.InterestIcon }, new UnityAction[] { ResetInterestPosts, ChangeLocalCountry, null });
    }

    public void ResetInterestPosts()
    {
        isLocal = false;
        ResetPosts(true);
    }

    public void ResetLocalPosts()
    {
        isLocal = true;
        ResetPosts(true);
    }

    public void ChangeLocalCountry()
    {
        cmbLocalCountry.Combo.Click();
    }

    public void OnLocalCountry()
    {
        if (cmbLocalCountry.SelectedIndex == -1)
            return;

        if (!StateManager.Instance.HasState(cmbLocalCountry.GetSelectedId()))
        {
            localCountryId = cmbLocalCountry.GetSelectedId();
            localStateId = -1;
            ResetLocalPosts();
            return;
        }

        StartCoroutine(DelayedStateClick());
    }

    private IEnumerator DelayedStateClick()
    {
        yield return null;
        cmbLocalState.Combo.Click();
    }

    public void OnLocalState()
    {
        if (cmbLocalState.SelectedIndex == -1)
            return;

        localCountryId = cmbLocalCountry.GetSelectedId();
        localStateId = cmbLocalState.GetSelectedId();
        ResetLocalPosts();
    }


    public void GetPosts(int startLoopIdx, object userData, int direction)
    {
        if (userData == null)
            return;

        FeedUserData feedUserData = (FeedUserData)userData;

        if (feedUserData.PostId == -1L || direction == 3)
            ScreenDialog.Instance.Display();

        RadioFeedRequest request = new RadioFeedRequest
        {
            Chunk = startLoopIdx,

            StartDateTime = feedUserData.PublicationDateTime,
            Direction = direction,
            Count = feedUserData.PostId == -1L ? feedCount + feedCount : feedCount,

            ReactionAppUserId = StateManager.Instance.AppUser.Id,

            PostTypeId = PostType.Radio,
            AppUserId = -1L, // appUserId,
            CountryId = favoriteAppUserId != -1 ? -1 : isLocal ? localCountryId : StateManager.Instance.InterestLocality.CountryId,
            StateId = favoriteAppUserId != -1 ? -1 : isLocal ? localStateId : StateManager.Instance.InterestLocality.StateId,
            Status = 1,

            FavoriteAppUserId = favoriteAppUserId,
            SelectedAppUserId = -1L
        };

        radioService.GetFeed(request);
    }

    public void ApplyPosts(RadioFeedResponse response)
    {
        if (txtDebug != null)
            for (int i = 0; i < valueDates.Length; i++)
                valueDates[i] = valueDates[i].Replace("<color=red>", "").Replace("</color>", "");

        gobEmptyFeed.SetActive(response.Total == 0 && favoriteAppUserId == -1L);
        if (gobEmptyFavorite != null)
            gobEmptyFavorite.SetActive(response.Total == 0 && favoriteAppUserId != -1L);

        int startLoopIdx = response.Chunk % loopFeed.ValuesCount;

        if (response.Direction < 3)
        {
            for (int i = 0; i < response.RadioFeeds.Count; i++)
            {
                int k = (startLoopIdx + i) % loopFeed.ValuesCount;
                UpdateValue(response.RadioFeeds[i], loopFeed[k]);
                UpdateDebug(k, response.RadioFeeds[i]);
            }

            if (resetting)
            {
                for (int i = response.RadioFeeds.Count; i < loopFeed.ValuesCount; i++)
                {
                    int k = (startLoopIdx + i) % loopFeed.ValuesCount;
                    UpdateValue(emptyRadioFeed, loopFeed[k]);
                    UpdateDebug(k, emptyRadioFeed);
                }
                Invoke(nameof(ResetSelectedIndex), 0.2f);
                resetting = false;
            }
            else
            {
                for (int i = response.RadioFeeds.Count; i < feedCount; i++)
                {
                    int k = (startLoopIdx + i) % loopFeed.ValuesCount;
                    UpdateValue(emptyRadioFeed, loopFeed[k]);
                    UpdateDebug(k, emptyRadioFeed);
                }
            }
        }
        else
        {
            int n = feedCount - response.RadioFeeds.Count;
            for (int i = 0; i < n; i++)
            {
                int k = (startLoopIdx + i) % loopFeed.ValuesCount;
                UpdateValue(emptyRadioFeed, loopFeed[k]);
                UpdateDebug(k, emptyRadioFeed);
            }

            for (int i = 0; i < response.RadioFeeds.Count; i++)
            {
                int k = (startLoopIdx + n + i) % loopFeed.ValuesCount;
                UpdateValue(response.RadioFeeds[i], loopFeed[k]);
                UpdateDebug(k, response.RadioFeeds[i]);
            }
        }
        loopFeed.RefreshVisibleValues();

        if (txtDebug != null)
            txtDebug.TextValue = String.Join('\n', valueDates);

        ScreenDialog.Instance.Hide();

        if (response.Direction == 3 && response.RadioFeeds.Count > 0)
        {
            int dataIndex = (startLoopIdx + feedCount - response.RadioFeeds.Count) % loopFeed.ValuesCount;

            if (smoothReload > 0f)
            {
                loopFeed.SelectedIndex = (startLoopIdx + feedCount) % loopFeed.ValuesCount;
                loopFeed.SelectSmooth(dataIndex);
            }
            else
                loopFeed.SelectedIndex = dataIndex;
        }
    }

    private void ResetSelectedIndex()
    {
        loopFeed.SelectedIndex = 0;
    }

    public void UpdateValue(RadioFeed radioFeed, LoopScrollerValue loopValue)
    {
        bool empty = radioFeed.PublicationDateTime.Year == 1753;
        loopValue.ItemIdx = empty ? 0 : 1;
        loopValue.ItemSize = empty ? 2000 : 460;
        loopValue.Reset(loopFeed.LoopItems[loopValue.ItemIdx].LoopItem, empty ? null : new RadioUserData(radioFeed.PostId, radioFeed.PublicationDateTime, radioFeed.Url));

        if (empty)
            return;

        loopValue.GetSprite(0)?.Destroy();
        loopValue.SetSprite(0, radioFeed.TitleSprite);
        loopValue.SetText(1, $"<line-height=70%>{radioFeed.Title}");

        loopValue.SetText(2, radioFeed.RadioType);
        loopValue.SetText(3, radioFeed.RadioLanguage);

        loopValue.SetCheck(0, radioFeed.Favorite != 0);
    }

    public void SelectValue(int idx)
    {
        selectedIdx = idx % loopFeed.ValuesCount;

        onValueSelected.Invoke(((FeedUserData)loopFeed[selectedIdx].UserData).PostId);
    }

    public void ApplyDetailPost(RadioFeed radioFeed)
    {
        UpdateValue(radioFeed, loopFeed[selectedIdx]);

        loopFeed.RefreshVisibleValues();
    }

    // AppUser

    long favoriteAppUserId = -1;

    private void SetAppUserFavorite()
    {
        if (tggFavorite.Value == null)
            tggFavorite.Value = "0";

        favoriteAppUserId = tggFavorite.Value == "1" ? StateManager.Instance.AppUser.Id : -1;
    }

    public void ApplyAppUserFavorite()
    {
        SetAppUserFavorite();

        ResetPosts(true);
    }

    // Play

    public void Play(int idx)
    {
        Application.OpenURL(((RadioUserData)loopFeed[idx % loopFeed.ValuesCount].UserData).Url);
    }

    // Favorite

    public void ApplyFavorite(int dataIndex, bool check)
    {
        int k = dataIndex % loopFeed.ValuesCount;
        loopFeed[k].SetCheck(0, check);

        Favorite favorite = new Favorite(((FeedUserData)loopFeed[k].UserData).PostId, StateManager.Instance.AppUser.Id);
        if (check)
            radioService.RegisterFavorite(favorite);
        else
        {
            radioService.DeleteFavorite(favorite);

            if (favoriteAppUserId != -1)
                ResetPosts(true);
        }
    }

    public void ApplyDetailFavorite(bool check)
    {
        loopFeed[selectedIdx].SetCheck(0, check);

        loopFeed.RefreshVisibleValues();

        MustReset = true;
    }

    // Errors

    public void OnSendError(String error)
    {
        ChoiceDialog.Instance.Message(1, new String[] { $"{error}\n¿Deseas intentar de nuevo ahora?" }, new UnityAction[] { () => ResetPosts(true), ChangePageOnError }, new String[] { "Sí", "No" });
    }

    public void OnResponseError(String error)
    {
        ChoiceDialog.Instance.Message(2, new String[] { $"{error}\n¿Deseas cargar de nuevo ahora?" }, new UnityAction[] { () => ResetPosts(true), ChangePageOnError }, new String[] { "Sí", "No" });
    }

    public void OnTimeoutError(String error)
    {
        ChoiceDialog.Instance.Message(0, new String[] { timeoutError }, new UnityAction[] { () => ResetPosts(true) , ChangePageOnError }, new String[] { "Sí", "No" });
    }

    private void ChangePageOnError()
    {
        MustReset = true;
        PageManager.Instance.ChangePage(pagMenu);
    }

    // Debug

    String[] valueDates;

    public void UpdateDebug(int k, RadioFeed radioFeed)
    {
        if (radioFeed.PublicationDateTime.Year == 1753)
            valueDates[k] = "<color=red>--:--:--:---- : -1</color>";
        else
            valueDates[k] = $"<color=red>{radioFeed.PublicationDateTime.ToString("HH:mm:ss:ffff")} : {radioFeed.Title}</color>";

    }

    public void UpdateOverlay(int idx)
    {
        if (trfOverlay == null)
            return;

        if (loopFeed.ValuesCount == 0)
            return;

        trfOverlay.anchoredPosition = new Vector2(trfOverlay.anchoredPosition.x, -.5f - 22.2f * (idx % loopFeed.ValuesCount));
    }
}