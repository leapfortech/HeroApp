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

public class TaleFeedAction : MonoBehaviour
{
    [Space]
    [Title("Feed")]
    [SerializeField]
    int feedCount = 20;
    [SerializeField]
    LoopScroller loopFeed = null;
    [SerializeField]
    GameObject txtEmpty;
    [SerializeField]
    float smoothReload = 1f;

    [Title("Locality")]
    [SerializeField]
    ToggleGroup tggLocality = null;
    [SerializeField]
    Text lblLocality = null;
    [SerializeField]
    Text txtLocality = null;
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
    [SerializeField]
    UnityLongEvent onCommentSelected = null;

    TaleService taleService;
    int selectedIdx = -1;
    readonly TaleFeed emptyTaleFeed = new TaleFeed();

    public bool MustReset { get; set; } = true;
    private bool resetting = false;

    private void Awake()
    {
        taleService = GetComponent<TaleService>();
    }

    private void Start()
    {
        btnLocality?.AddAction(DisplayLocalityMenu);
    }

    public bool SetMustReset()
    {
        MustReset = true;
        return true;
    }

    public void CreateLoopFeed()
    {
        int valueCount = feedCount * 4;

        valueDates = new String[valueCount];

        loopFeed.ClearValues();
        for (int k = 0; k < valueCount; k++)
        {
            LoopScrollerValue loopValue = new LoopScrollerValue(loopFeed.LoopItems[0].LoopItem, null);
            UpdateValue(emptyTaleFeed, loopValue);
            loopFeed.AddValue(loopValue);

            valueDates[k] = "--:--:--:---- : -1";
        }
        loopFeed.ApplyValues();
    }

    public void ResetPosts(bool force)
    {
        if (tggLocality != null)
        { 
            if (tggLocality.Value == null)
                SetLocality();

            if (txtLocality != null)
            {
                if (!interestLocality)
                {
                    lblLocality.TextValue = "Historias cerca de ti en";
                    txtLocality.TextValue = GetCurrentName(false);
                }
                else
                {
                    lblLocality.TextValue = "Historias de tu tierra en";
                    txtLocality.TextValue = GetInterestName(false);
                }
            }
        }

        if (!MustReset && !force)
            return;

        UpdateOverlay(0);

        txtEmpty.SetActive(false);

        resetting = true;
        GetPosts(0, new TaleUserData(-1, DateTime.UtcNow), 2);

        MustReset = false;
    }

    private String GetCurrentName(bool menu)
    {
        if ((isCurrentLocal && !menu) || (!isCurrentLocal && menu))
            return localCurrentStateId == -1L ? vllCountry.FindRecordCellString(localCurrentCountryId, 0) : vllState.FindRecordCellString(localCurrentStateId, 1);

        return StateManager.Instance.CurrentLocality.StateId == -1L ? vllCountry.FindRecordCellString(StateManager.Instance.CurrentLocality.CountryId, 0)
                                                                    : vllState.FindRecordCellString(StateManager.Instance.CurrentLocality.StateId, 1);
    }

    private String GetInterestName(bool menu)
    {
        if ((isInterestLocal && !menu) || (!isInterestLocal && menu))
            return localInterestStateId == -1L ? vllCountry.FindRecordCellString(localInterestCountryId, 0) : vllState.FindRecordCellString(localInterestStateId, 1);

        return StateManager.Instance.InterestLocality.StateId == -1L ? vllCountry.FindRecordCellString(StateManager.Instance.InterestLocality.CountryId, 0)
                                                                     : vllState.FindRecordCellString(StateManager.Instance.InterestLocality.StateId, 1);
    }

    bool isCurrentLocal = false;
    long localCurrentCountryId = -1L;
    long localCurrentStateId = -1L;

    bool isInterestLocal = false;
    long localInterestCountryId = -1L;
    long localInterestStateId = -1L;

    public void ResetLocal()
    {
        isCurrentLocal = false;
        localCurrentCountryId = -1L;
        localCurrentStateId = -1L;

        isInterestLocal = false;
        localInterestCountryId = -1L;
        localInterestStateId = -1L;
    }

    public void DisplayLocalityMenu()
    {
        if (!interestLocality)
        {
            if (!isCurrentLocal)
            {
                if (localCurrentCountryId != -1L)
                    ChoiceDialog.Instance.Message(3, FeedHelper.LocalityTitle, new String[] { FeedHelper.LocalTitle, GetCurrentName(true) }, new Sprite[] { FeedHelper.Instance.LocalIcon }, new UnityAction[] { ResetLocalPosts, ChangeLocalCountry, null });
                else
                    ChangeLocalCountry();
            }
            else
                ChoiceDialog.Instance.Message(3, FeedHelper.LocalityTitle, new String[] { FeedHelper.CurrentTitle, GetCurrentName(true) }, new Sprite[] { FeedHelper.Instance.CurrentIcon }, new UnityAction[] { ResetLocalityPosts, ChangeLocalCountry, null });
        }
        else
        {
            if (!isInterestLocal)
            {
                if (localInterestCountryId != -1L)
                    ChoiceDialog.Instance.Message(3, FeedHelper.LocalityTitle, new String[] { FeedHelper.LocalTitle, GetInterestName(true) }, new Sprite[] { FeedHelper.Instance.LocalIcon }, new UnityAction[] { ResetLocalPosts, ChangeLocalCountry, null });
                else
                    ChangeLocalCountry();
            }
            else
                ChoiceDialog.Instance.Message(3, FeedHelper.LocalityTitle, new String[] { FeedHelper.InterestTitle, GetInterestName(true) }, new Sprite[] { FeedHelper.Instance.InterestIcon }, new UnityAction[] { ResetLocalityPosts, ChangeLocalCountry, null });
        }
    }

    public void ResetLocalityPosts()
    {
        if (!interestLocality)
            isCurrentLocal = false;
        else
            isInterestLocal = false;
        ResetPosts(true);
    }

    public void ResetLocalPosts()
    {
        if (!interestLocality)
            isCurrentLocal = true;
        else
            isInterestLocal = true;
        ResetPosts(true);
    }

    public int[] GetDefaultCountryIndexes()
    {
        if (!interestLocality)
            return new int[] { isCurrentLocal ? localCurrentStateId == -1L ? vllCountry.FindRecord(localCurrentCountryId).Index : vllState.FindRecord(localCurrentStateId).Index : vllCountry.FindRecord(StateManager.Instance.CurrentLocality.CountryId).Index };
        return new int[] { isInterestLocal ? localInterestStateId == -1L ? vllCountry.FindRecord(localInterestCountryId).Index : vllState.FindRecord(localInterestStateId).Index : vllCountry.FindRecord(StateManager.Instance.InterestLocality.CountryId).Index };
    }

    bool startChangeCountry = false;
    public void ChangeLocalCountry()
    {
        startChangeCountry = true;
        cmbLocalCountry.ResetSelectedIndexes();
    }

    private IEnumerator DelayedCountryClick()
    {
        yield return null;
        cmbLocalCountry.Combo.Click();
    }

    public void OnLocalCountry()
    {
        if (cmbLocalCountry.SelectedIndex == -1)
            return;

        if (startChangeCountry)
        {
            startChangeCountry = false;
            StartCoroutine(DelayedCountryClick());
            return;
        }

        if (!StateManager.Instance.HasState(cmbLocalCountry.GetSelectedId()))
        {
            if (!interestLocality)
            {
                localCurrentCountryId = cmbLocalCountry.GetSelectedId();
                localCurrentStateId = -1;
            }
            else
            {
                localInterestCountryId = cmbLocalCountry.GetSelectedId();
                localInterestStateId = -1;
            }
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

        if (!interestLocality)
        {
            localCurrentCountryId = cmbLocalCountry.GetSelectedId();
            localCurrentStateId = cmbLocalState.GetSelectedId();
        }
        else
        {
            localInterestCountryId = cmbLocalCountry.GetSelectedId();
            localInterestStateId = cmbLocalState.GetSelectedId();
        }
        ResetLocalPosts();
    }

    public void GetPosts(int startLoopIdx, object userData, int direction)
    {
        if (userData == null)
            return;

        FeedUserData feedUserData = (FeedUserData)userData;

        if (feedUserData.PostId == -1L || direction == 3)
            ScreenDialog.Instance.Display();

        TaleFeedRequest request = new TaleFeedRequest
        {
            Chunk = startLoopIdx,

            StartDateTime = feedUserData.PublicationDateTime,
            Direction = direction,
            Count = feedUserData.PostId == -1L ? feedCount + feedCount : feedCount,

            ReactionAppUserId = StateManager.Instance.AppUser.Id,

            PostTypeId = PostType.Tale,
            AppUserId = appUserId,
            CountryId = appUserId != -1 ? -1 : interestLocality ? isInterestLocal ? localInterestCountryId : StateManager.Instance.InterestLocality.CountryId : isCurrentLocal ? localCurrentCountryId : StateManager.Instance.CurrentLocality.CountryId,
            StateId = appUserId != -1 ? -1 : interestLocality ? isInterestLocal ? localInterestStateId : StateManager.Instance.InterestLocality.StateId : isCurrentLocal ? localCurrentStateId : StateManager.Instance.CurrentLocality.StateId,
            Status = 1,

            FavoriteAppUserId = -1L,
            SelectedAppUserId = -1L
        };

        taleService.GetFeed(request);
    }

    public void ApplyPosts(TaleFeedResponse response)
    {
        if (txtDebug != null)
            for (int i = 0; i < valueDates.Length; i++)
                valueDates[i] = valueDates[i].Replace("<color=red>", "").Replace("</color>", "");

        txtEmpty.SetActive(response.Total == 0);

        int startLoopIdx = response.Chunk % loopFeed.ValuesCount;

        if (response.Direction < 3)
        {
            for (int i = 0; i < response.TaleFeeds.Count; i++)
            {
                int k = (startLoopIdx + i) % loopFeed.ValuesCount;
                UpdateValue(response.TaleFeeds[i], loopFeed[k]);
                UpdateDebug(k, response.TaleFeeds[i]);
            }

            if (resetting)
            {
                for (int i = response.TaleFeeds.Count; i < loopFeed.ValuesCount; i++)
                {
                    int k = (startLoopIdx + i) % loopFeed.ValuesCount;
                    UpdateValue(emptyTaleFeed, loopFeed[k]);
                    UpdateDebug(k, emptyTaleFeed);
                }
                Invoke(nameof(ResetSelectedIndex), 0.2f);
                resetting = false;
            }
            else
            {
                for (int i = response.TaleFeeds.Count; i < feedCount; i++)
                {
                    int k = (startLoopIdx + i) % loopFeed.ValuesCount;
                    UpdateValue(emptyTaleFeed, loopFeed[k]);
                    UpdateDebug(k, emptyTaleFeed);
                }
            }
        }
        else
        {
            int n = feedCount - response.TaleFeeds.Count;
            for (int i = 0; i < n; i++)
            {
                int k = (startLoopIdx + i) % loopFeed.ValuesCount;
                UpdateValue(emptyTaleFeed, loopFeed[k]);
                UpdateDebug(k, emptyTaleFeed);
            }

            for (int i = 0; i < response.TaleFeeds.Count; i++)
            {
                int k = (startLoopIdx + n + i) % loopFeed.ValuesCount;
                UpdateValue(response.TaleFeeds[i], loopFeed[k]);
                UpdateDebug(k, response.TaleFeeds[i]);
            }
        }
        loopFeed.RefreshVisibleValues();

        if (txtDebug != null)
            txtDebug.TextValue = String.Join('\n', valueDates);

        ScreenDialog.Instance.Hide();

        if (response.Direction == 3 && response.TaleFeeds.Count > 0)
        {
            int dataIndex = (startLoopIdx + feedCount - response.TaleFeeds.Count) % loopFeed.ValuesCount;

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

    public void UpdateValue(TaleFeed taleFeed, LoopScrollerValue loopValue)
    {
        bool empty = taleFeed.PublicationDateTime.Year == 1753;
        loopValue.ItemIdx = empty ? 0 : 1;
        loopValue.ItemSize = empty ? 2000 : taleFeed.TitleSprite == null ? 757 : 1377;
        loopValue.Reset(loopFeed.LoopItems[loopValue.ItemIdx].LoopItem, empty ? null : new TaleUserData(taleFeed.PostId, taleFeed.PublicationDateTime, taleFeed.ReactionCounts));

        if (empty)
            return;

        loopValue.GetSprite(0)?.Destroy();
        loopValue.SetSprite(0, taleFeed.TitleSprite);
        loopValue.GetSprite(1)?.Destroy();
        loopValue.SetSprite(1, taleFeed.ThumbnailSprite);
        loopValue.SetText(2, $"@{taleFeed.Alias}");
        loopValue.SetText(3, $"Originari@ de {taleFeed.InterestLocality}");
        loopValue.SetText(4, $"Vive en {taleFeed.CurrentLocality}");
        loopValue.SetText(5, $"<line-height=70%>{taleFeed.Title}");
        loopValue.SetText(6, $"<line-height=80%>{(taleFeed.Description.Length > 120 ? taleFeed.Description[0..119] + "..." : taleFeed.Description).Replace("\r", "").Replace("\n\n", " ").Replace('\n', ' ')}");

        for (int i = 0; i < 4; i++)
        {
            loopValue.SetText(7 + i, $"{FeedHelper.Instance.FormatCount(taleFeed.ReactionCounts[i])}");
            loopValue.SetCheck(i, taleFeed.ReactionPhraseId == i + 1);
        }

        loopValue.SetText(11, taleFeed.CommentCount == 0 ? "Sin comentarios" : $"{FeedHelper.Instance.FormatCount(taleFeed.CommentCount)} {(taleFeed.CommentCount == 1 ? "comentario" : "comentarios")}");

        int reactionCount = taleFeed.ReactionCounts[0] + taleFeed.ReactionCounts[1] + taleFeed.ReactionCounts[2] + taleFeed.ReactionCounts[3];
        loopValue.SetText(12, reactionCount == 0 ? "Sin reacciones" : $"{FeedHelper.Instance.FormatCount(reactionCount)} {(reactionCount == 1 ? "reacción" : "reacciones")}");
    }

    public void SelectValue(int idx)
    {
        selectedIdx = idx % loopFeed.ValuesCount;
        onValueSelected.Invoke(((FeedUserData)loopFeed[selectedIdx].UserData).PostId);
    }

    public void SelectComment(int idx)
    {
        selectedIdx = idx % loopFeed.ValuesCount;
        onCommentSelected.Invoke(((FeedUserData)loopFeed[selectedIdx].UserData).PostId);
    }

    public void ApplyDetailPost(TaleFeed taleFeed)
    {
        UpdateValue(taleFeed, loopFeed[selectedIdx]);

        loopFeed.RefreshVisibleValues();
    }

    // AppUser

    long appUserId = -1;

    public void ApplyAppUser(bool appUser)
    {
        appUserId = appUser ? StateManager.Instance.AppUser.Id : -1;

        //ResetPosts(true);
    }

    // Locality

    bool interestLocality = false;

    public void SetLocality()
    {
        if (tggLocality.Value == null)
            tggLocality.Value = "0";

        interestLocality = tggLocality.Value == "1";
    }

    public void ApplyLocality()
    {
        SetLocality();

        ResetPosts(true);
    }

    public void ChangeLocality(bool isInterest)
    {
        if (isInterest == interestLocality)
            MustReset = true;
    }

    // Reaction

    public void ApplyReaction1(int dataIndex, bool check)
    {
        ApplyReaction(1, dataIndex, check);
    }

    public void ApplyReaction2(int dataIndex, bool check)
    {
        ApplyReaction(2, dataIndex, check);
    }

    public void ApplyReaction3(int dataIndex, bool check)
    {
        ApplyReaction(3, dataIndex, check);
    }

    public void ApplyReaction4(int dataIndex, bool check)
    {
        ApplyReaction(4, dataIndex, check);
    }

    private void ApplyReaction(int reactionPhraseId, int dataIndex, bool check)
    {
        selectedIdx = dataIndex % loopFeed.ValuesCount;
        LoopScrollerValue loopValue = loopFeed[selectedIdx];
        TaleUserData userData;

        int reactionCount = 0;
        for (int i = 0; i < 4; i++)
            if (loopValue.GetCheck(i))
            {
                userData = (TaleUserData)loopValue.UserData;
                taleService.DeleteReaction(new Reaction(-1, userData.PostId, StateManager.Instance.AppUser.Id));

                userData.ReactionCounts[i]--;
                loopValue.SetText(7 + i, $"{FeedHelper.Instance.FormatCount(userData.ReactionCounts[i])}");
                loopValue.SetCheck(i, false);

                reactionCount = userData.ReactionCounts[0] + userData.ReactionCounts[1] + userData.ReactionCounts[2] + userData.ReactionCounts[3];
                loopValue.SetText(12, reactionCount == 0 ? "Sin reacciones" : $"{FeedHelper.Instance.FormatCount(reactionCount)} {(reactionCount == 1 ? "reacción" : "reacciones")}");

                loopFeed.RefreshVisibleValues();
                //break;
            }

        if (!check)
            return;

        userData = (TaleUserData)loopValue.UserData;
        taleService.RegisterReaction(new Reaction(reactionPhraseId, userData.PostId, StateManager.Instance.AppUser.Id));

        userData.ReactionCounts[reactionPhraseId - 1]++;
        loopValue.SetText(7 + reactionPhraseId - 1, $"{FeedHelper.Instance.FormatCount(userData.ReactionCounts[reactionPhraseId - 1])}");
        loopValue.SetCheck(reactionPhraseId - 1, true);

        reactionCount = userData.ReactionCounts[0] + userData.ReactionCounts[1] + userData.ReactionCounts[2] + userData.ReactionCounts[3];
        loopValue.SetText(12, reactionCount == 0 ? "Sin reacciones" : $"{FeedHelper.Instance.FormatCount(reactionCount)} {(reactionCount == 1 ? "reacción" : "reacciones")}");

        loopFeed.RefreshVisibleValues();
    }

    public void ApplyDetailReaction(long previousReactionPhraseId, long reactionPhraseId, bool check)
    {
        TaleUserData userData = (TaleUserData)loopFeed[selectedIdx].UserData;

        int previousIndex = Convert.ToInt32(previousReactionPhraseId) - 1;
        int newIndex = Convert.ToInt32(reactionPhraseId) - 1;

        if (previousReactionPhraseId > 0)
        {
            userData.ReactionCounts[previousIndex]--;

            loopFeed[selectedIdx].SetText(7 + previousIndex, $"{FeedHelper.Instance.FormatCount(userData.ReactionCounts[previousIndex])}");
            loopFeed[selectedIdx].SetCheck(previousIndex, false);
        }

        if (check)
        {
            userData.ReactionCounts[newIndex]++;

            loopFeed[selectedIdx].SetText(7 + newIndex, $"{FeedHelper.Instance.FormatCount(userData.ReactionCounts[newIndex])}");
            loopFeed[selectedIdx].SetCheck(newIndex, true);
        }

        int reactionCount = userData.ReactionCounts[0] + userData.ReactionCounts[1] + userData.ReactionCounts[2] + userData.ReactionCounts[3];
        loopFeed[selectedIdx].SetText(12, reactionCount == 0 ? "Sin reacciones" : $"{FeedHelper.Instance.FormatCount(reactionCount)} {(reactionCount == 1 ? "reacción" : "reacciones")}");

        loopFeed.RefreshVisibleValues();
    }

    public void ApplyCommentCount(int commentCount)
    {
        loopFeed[selectedIdx].SetText(11, commentCount == 0 ? "Sin comentarios" : $"{FeedHelper.Instance.FormatCount(commentCount)} {(commentCount == 1 ? "comentario" : "comentarios")}");

        loopFeed.RefreshVisibleValues();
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

    public void UpdateDebug(int k, TaleFeed taleFeed)
    {
        if (taleFeed.PublicationDateTime.Year == 1753)
            valueDates[k] = "<color=red>--:--:--:---- : -1</color>";
        else
            valueDates[k] = $"<color=red>{taleFeed.PublicationDateTime.ToString("HH:mm:ss:ffff")} : {taleFeed.Title}</color>";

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