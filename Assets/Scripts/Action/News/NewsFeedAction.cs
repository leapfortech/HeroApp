using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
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

public class NewsFeedAction : MonoBehaviour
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
    Text txtLocality = null;
    [SerializeField]
    Button btnLocality = null;
    [Space, SerializeField]
    String localityTitle = null;
    [Space, SerializeField]
    String interestTitle = null;
    [SerializeField]
    Sprite interestIcon = null;
    [Space, SerializeField]
    String localTitle = null;
    [SerializeField]
    Sprite localIcon = null;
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

    NewsService newsService;
    int selectedIdx = -1;
    readonly NewsFeed emptyNewsFeed = new NewsFeed();

    public bool MustReset { get; set; } = true;
    private bool resetting = false;

    private void Awake()
    {
        newsService = GetComponent<NewsService>();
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
            UpdateValue(emptyNewsFeed, loopValue);
            loopFeed.AddValue(loopValue);

            valueDates[k] = "--:--:--:---- : -1";
        }
        loopFeed.ApplyValues();
    }

    public void ResetPosts(bool force)
    {
        if (txtLocality != null)
            txtLocality.TextValue = GetLocalityName(false);

        if (!MustReset && !force)
            return;

        UpdateOverlay(0);

        txtEmpty.SetActive(false);

        resetting = true;
        GetPosts(0, new NewsUserData(-1, DateTime.UtcNow), 2);

        MustReset = false;
    }

    private String GetLocalityName(bool menu)
    {
        if ((isLocal && !menu) || (!isLocal && menu))
            return localStateId == -1L ? vllCountry.FindRecordCellString(localCountryId, 0) : vllState.FindRecordCellString(localStateId, 1);

        return StateManager.Instance.InterestLocality.StateId == -1L ? vllCountry.FindRecordCellString(StateManager.Instance.InterestLocality.CountryId, 0) :
                                                                       vllState.FindRecordCellString(StateManager.Instance.InterestLocality.StateId, 1);
    }

    bool isLocal = false;
    long localCountryId = -1L;
    long localStateId = -1L;

    public void ResetLocal()
    {
        localCountryId = -1L;
        localStateId = -1L;
    }

    public void DisplayLocalityMenu()
    {
        if (!isLocal)
        {
            if (localCountryId != -1L)
                ChoiceDialog.Instance.Message(3, localityTitle, new String[] { localTitle, GetLocalityName(true) }, new Sprite[] { localIcon }, new UnityAction[] { ResetLocalPosts, ChangeLocalCountry, null });
            else
                ChangeLocalCountry();
        }
        else
            ChoiceDialog.Instance.Message(3, localityTitle, new String[] { interestTitle, GetLocalityName(true) }, new Sprite[] { interestIcon }, new UnityAction[] { ResetInterestPosts, ChangeLocalCountry, null });
    }

    //private IEnumerator DelayedLocalityMenu()
    //{
    //    yield return null;
    //    DisplayLocalityMenu();
    //}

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

    //private IEnumerator DelayedCountryClick()
    //{
    //    yield return null;
    //    cmbLocalCountry.Combo.Click();
    //}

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

        NewsFeedRequest request = new NewsFeedRequest
        {
            Chunk = startLoopIdx,

            StartDateTime = feedUserData.PublicationDateTime,
            Direction = direction,
            Count = feedUserData.PostId == -1L ? feedCount + feedCount : feedCount,

            ReactionAppUserId = StateManager.Instance.AppUser.Id,

            PostTypeId = PostType.News,
            AppUserId = appUserId,
            CountryId = appUserId != -1 ? -1 : isLocal ? localCountryId : StateManager.Instance.InterestLocality.CountryId,
            StateId = appUserId != -1 ? -1 : isLocal ? localStateId : StateManager.Instance.InterestLocality.StateId,
            Status = 1,

            NewsTypeIds = typeIds,

            FavoriteAppUserId = -1L,
            SelectedAppUserId = -1L
        };

        newsService.GetFeed(request);
    }

    public void ApplyPosts(NewsFeedResponse response)
    {
        if (txtDebug != null)
            for (int i = 0; i < valueDates.Length; i++)
                valueDates[i] = valueDates[i].Replace("<color=red>", "").Replace("</color>", "");

        txtEmpty.SetActive(response.Total == 0);

        int startLoopIdx = response.Chunk % loopFeed.ValuesCount;

        if (response.Direction < 3)
        {
            for (int i = 0; i < response.NewsFeeds.Count; i++)
            {
                int k = (startLoopIdx + i) % loopFeed.ValuesCount;
                UpdateValue(response.NewsFeeds[i], loopFeed[k]);
                UpdateDebug(k, response.NewsFeeds[i]);
            }

            if (resetting)
            {
                for (int i = response.NewsFeeds.Count; i < loopFeed.ValuesCount; i++)
                {
                    int k = (startLoopIdx + i) % loopFeed.ValuesCount;
                    UpdateValue(emptyNewsFeed, loopFeed[k]);
                    UpdateDebug(k, emptyNewsFeed);
                }
                Invoke(nameof(ResetSelectedIndex), 0.2f);
                resetting = false;
            }
            else
            {
                for (int i = response.NewsFeeds.Count; i < feedCount; i++)
                {
                    int k = (startLoopIdx + i) % loopFeed.ValuesCount;
                    UpdateValue(emptyNewsFeed, loopFeed[k]);
                    UpdateDebug(k, emptyNewsFeed);
                }
            }
        }
        else
        {
            int n = feedCount - response.NewsFeeds.Count;
            for (int i = 0; i < n; i++)
            {
                int k = (startLoopIdx + i) % loopFeed.ValuesCount;
                UpdateValue(emptyNewsFeed, loopFeed[k]);
                UpdateDebug(k, emptyNewsFeed);
            }

            for (int i = 0; i < response.NewsFeeds.Count; i++)
            {
                int k = (startLoopIdx + n + i) % loopFeed.ValuesCount;
                UpdateValue(response.NewsFeeds[i], loopFeed[k]);
                UpdateDebug(k, response.NewsFeeds[i]);
            }
        }
        loopFeed.RefreshVisibleValues();

        if (txtDebug != null)
            txtDebug.TextValue = String.Join('\n', valueDates);

        ScreenDialog.Instance.Hide();

        if (response.Direction == 3 && response.NewsFeeds.Count > 0)
        {
            int dataIndex = (startLoopIdx + feedCount - response.NewsFeeds.Count) % loopFeed.ValuesCount;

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

    public void UpdateValue(NewsFeed newsFeed, LoopScrollerValue loopValue)
    {
        bool empty = newsFeed.PublicationDateTime.Year == 1753;
        loopValue.ItemIdx = empty ? 0 : 1;
        loopValue.ItemSize = empty ? 2000 : newsFeed.TitleSprite == null ? 812 : 1484;
        loopValue.Reset(loopFeed.LoopItems[loopValue.ItemIdx].LoopItem, empty ? null : new NewsUserData(newsFeed.PostId, newsFeed.PublicationDateTime, newsFeed.ReactionCounts));

        if (empty)
            return;

        int width = 9;
        int pad = (int)(((newsFeed.NewsType.Length > width ? 0 : (width - newsFeed.NewsType.Length) / 2f)) * 4);

        loopValue.GetSprite(0)?.Destroy();
        loopValue.SetSprite(0, newsFeed.TitleSprite);
        loopValue.SetText(1, $"<line-height=70%>{newsFeed.Title}");
        loopValue.SetText(2, $"<line-height=80%>{(newsFeed.Description.Length > 120 ? newsFeed.Description[0..119] + "..." : newsFeed.Description).Replace("\r", "").Replace("\n\n", " ").Replace('\n', ' ')}");
        loopValue.SetText(3, newsFeed.NewsType);
        loopValue.SetText(4, newsFeed.Alias.Length > 18 ? newsFeed.Alias[0..15] + "..." : newsFeed.Alias);
        loopValue.SetText(5, newsFeed.DateTime.Value.ToString("dd/MM/yyyy", CultureInfo.GetCultureInfo("es-GT")));
        loopValue.SetText(6, String.IsNullOrEmpty(newsFeed.Source) ? "" : newsFeed.Source.Length > 22 ? newsFeed.Source[0..19] + "..." : newsFeed.Source);


        for (int i = 0; i < 4; i++)
        {
            loopValue.SetText(7 + i, $"{FeedHelper.Instance.FormatCount(newsFeed.ReactionCounts[i])}");
            loopValue.SetCheck(i, newsFeed.ReactionPhraseId == i + 1);
        }

        loopValue.SetText(11, newsFeed.CommentCount == 0 ? "Sin comentarios" : $"{FeedHelper.Instance.FormatCount(newsFeed.CommentCount)} {(newsFeed.CommentCount == 1 ? "comentario" : "comentarios")}");

        int reactionCount = newsFeed.ReactionCounts[0] + newsFeed.ReactionCounts[1] + newsFeed.ReactionCounts[2] + newsFeed.ReactionCounts[3];
        loopValue.SetText(12, reactionCount == 0 ? "Sin reacciones" : $"{FeedHelper.Instance.FormatCount(reactionCount)} {(reactionCount == 1 ? "reacción" : "reacciones")}");

        loopValue.SetActive(13, !String.IsNullOrWhiteSpace(newsFeed.Source));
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

    public void ApplyDetailPost(NewsFeed newsFeed)
    {
        UpdateValue(newsFeed, loopFeed[selectedIdx]);

        loopFeed.RefreshVisibleValues();
    }

    // Type

    List<long> typeIds = new List<long> { -1L };

    public void ApplyTypes(List<long> typeIds)
    {
        this.typeIds = typeIds;

        ResetPosts(true);
    }

    // AppUser

    long appUserId = -1;

    public void ApplyAppUser(bool appUser)
    {
        appUserId = appUser ? StateManager.Instance.AppUser.Id : -1;

        ResetPosts(true);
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
        NewsUserData userData;

        int reactionCount = 0;
        for (int i = 0; i < 4; i++)
            if (loopValue.GetCheck(i))
            {
                userData = (NewsUserData)loopValue.UserData;
                newsService.DeleteReaction(new Reaction(-1, userData.PostId, StateManager.Instance.AppUser.Id));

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

        userData = (NewsUserData)loopValue.UserData;
        newsService.RegisterReaction(new Reaction(reactionPhraseId, userData.PostId, StateManager.Instance.AppUser.Id));

        userData.ReactionCounts[reactionPhraseId - 1]++;
        loopValue.SetText(7 + reactionPhraseId - 1, $"{FeedHelper.Instance.FormatCount(userData.ReactionCounts[reactionPhraseId - 1])}");
        loopValue.SetCheck(reactionPhraseId - 1, true);

        reactionCount = userData.ReactionCounts[0] + userData.ReactionCounts[1] + userData.ReactionCounts[2] + userData.ReactionCounts[3];
        loopValue.SetText(12, reactionCount == 0 ? "Sin reacciones" : $"{FeedHelper.Instance.FormatCount(reactionCount)} {(reactionCount == 1 ? "reacción" : "reacciones")}");

        loopFeed.RefreshVisibleValues();
    }

    public void ApplyDetailReaction(long previousReactionPhraseId, long reactionPhraseId, bool check)
    {
        NewsUserData userData = (NewsUserData)loopFeed[selectedIdx].UserData;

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

    public void UpdateDebug(int k, NewsFeed newsFeed)
    {
        if (newsFeed.PublicationDateTime.Year == 1753)
            valueDates[k] = "<color=red>--:--:--:---- : -1</color>";
        else
            valueDates[k] = $"<color=red>{newsFeed.PublicationDateTime.ToString("HH:mm:ss:ffff")} : {newsFeed.Title}</color>";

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