using BIRa.Models;
using Supabase.Postgrest;

namespace BIRa.Services;

/// The signed-in user's businesses, which one is selected, their deadlines and checklist progress.
/// Data lives in Supabase. This class keeps a copy in memory so pages stay simple and fast,
/// and writes changes back. Components subscribe to <see cref="Changed"/> to re-render.
public class WorkspaceState
{
    private readonly Supabase.Client db;
    private readonly AuthState auth;
    private readonly List<Business> businesses = new();
    private readonly List<Deadline> deadlines = new();
    private readonly HashSet<string> doneSteps = new();
    private Business? current;
    private string? loadedFor;
    private bool loading;

    public WorkspaceState(Supabase.Client db, AuthState auth)
    {
        this.db = db;
        this.auth = auth;
        auth.Changed += OnAuthChanged;
    }

    /// The signed-in person's name, from their profile.
    public string UserName => auth.FullName;

    public DateOnly Today => DateOnly.FromDateTime(DateTime.Now);

    public IReadOnlyList<Business> Businesses => businesses;

    public bool HasBusiness => businesses.Count > 0;

    /// The selected business, or <see cref="Business.Empty"/> when there are none yet.
    public Business Current => current ?? Business.Empty;

    /// Deadlines for the selected business, soonest first.
    public IEnumerable<Deadline> CurrentDeadlines => DeadlinesFor(Current.Id);

    public IEnumerable<Deadline> DeadlinesFor(int businessId) =>
        deadlines.Where(d => d.BusinessId == businessId).OrderBy(d => d.DueDate);

    public bool IsLoaded { get; private set; }

    public bool LoadFailed { get; private set; }

    /// A short message when the last save or load failed. Shown as a banner.
    public string? ErrorMessage { get; private set; }

    public event Action? Changed;

    // ---------------------------------------------------------------- loading

    public async Task LoadAsync(bool force = false)
    {
        if (loading) return;
        if (IsLoaded && !force && loadedFor == auth.UserId) return;

        loading = true;
        LoadFailed = false;
        try
        {
            var businessRows = await db.From<BusinessRow>().Order(x => x.Id, Constants.Ordering.Ascending).Get();
            var deadlineRows = await db.From<DeadlineRow>().Order(x => x.DueDate, Constants.Ordering.Ascending).Get();
            var progressRows = await db.From<GuideProgressRow>().Get();

            businesses.Clear();
            deadlines.Clear();
            doneSteps.Clear();

            businesses.AddRange(businessRows.Models.Select(ToBusiness));
            deadlines.AddRange(deadlineRows.Models.Select(ToDeadline));
            foreach (var p in progressRows.Models) doneSteps.Add(StepKey((int)p.BusinessId, p.GuideId, p.StepId));

            current = businesses.FirstOrDefault();
            loadedFor = auth.UserId;
            IsLoaded = true;
            ErrorMessage = null;
        }
        catch (Exception)
        {
            LoadFailed = true;
            IsLoaded = false;
        }
        finally
        {
            loading = false;
        }

        Changed?.Invoke();
    }

    private void OnAuthChanged()
    {
        // Logging out, or a different person logging in: forget everything.
        if (!auth.IsSignedIn || (loadedFor is not null && loadedFor != auth.UserId)) Reset();
    }

    private void Reset()
    {
        businesses.Clear();
        deadlines.Clear();
        doneSteps.Clear();
        current = null;
        loadedFor = null;
        IsLoaded = false;
        LoadFailed = false;
        ErrorMessage = null;
        Changed?.Invoke();
    }

    public void DismissError()
    {
        ErrorMessage = null;
        Changed?.Invoke();
    }

    private void Fail(string message)
    {
        ErrorMessage = message;
        Changed?.Invoke();
    }

    // ---------------------------------------------------------------- selection

    public void Select(int businessId)
    {
        var business = businesses.FirstOrDefault(b => b.Id == businessId);
        if (business is null || business == current) return;

        current = business;
        Changed?.Invoke();
    }

    // ---------------------------------------------------------------- deadlines

    /// Marks a deadline filed (or not). The page updates right away, and is put back if saving fails.
    public async Task SetFiledAsync(int deadlineId, bool filed)
    {
        var deadline = deadlines.FirstOrDefault(d => d.Id == deadlineId);
        if (deadline is null) return;

        var wasFiled = deadline.IsFiled;
        var wasFiledOn = deadline.FiledOn;
        deadline.IsFiled = filed;
        deadline.FiledOn = filed ? Today : null;
        Changed?.Invoke();

        try
        {
            object? filedOn = filed ? Mapping.FromDate(Today) : null;
            await db.From<DeadlineRow>()
                .Where(x => x.Id == deadlineId)
                .Set(x => x.IsFiled, filed)
                .Set(x => x.FiledOn, filedOn)
                .Update();
        }
        catch (Exception)
        {
            deadline.IsFiled = wasFiled;
            deadline.FiledOn = wasFiledOn;
            Fail("We couldn’t save that change. Please try again.");
        }
    }

    // ---------------------------------------------------------------- businesses

    /// Adds a business and gives it a starter set of deadlines. Returns null if saving failed.
    public async Task<Business?> AddBusinessAsync(BusinessFormModel form)
    {
        var userId = auth.UserId;
        if (userId is null) return null;

        try
        {
            var inserted = await db.From<BusinessRow>().Insert(new BusinessRow
            {
                UserId = userId,
                Name = form.Name.Trim(),
                Kind = form.Kind,
                Regime = form.Regime,
                TaxType = form.TaxType,
                RdoCode = form.RdoCode.Trim(),
                RdoName = form.RdoName.Trim(),
                AvatarColor = businesses.Count % StarterDeadlines.AvatarPalette.Length,
            });

            var saved = inserted.Models.FirstOrDefault() ?? throw new InvalidOperationException("No row returned.");
            var business = ToBusiness(saved);
            businesses.Add(business);
            current ??= business;
            Changed?.Invoke();

            // Starter deadlines are a nice-to-have. If they fail, the business is still saved.
            try
            {
                var rows = StarterDeadlines.CreateStarterDeadlines(business, Today, 0)
                    .Select(d => ToRow(d, saved.Id))
                    .ToList();
                var insertedDeadlines = await db.From<DeadlineRow>().Insert(rows);
                deadlines.AddRange(insertedDeadlines.Models.Select(ToDeadline));
            }
            catch (Exception)
            {
                Fail("Your business was saved, but we couldn’t create its starter deadlines.");
            }

            Changed?.Invoke();
            return business;
        }
        catch (Exception)
        {
            Fail("We couldn’t save your business. Please check the details and try again.");
            return null;
        }
    }

    /// Saves edits. If the tax type changed, the unfiled percentage tax / VAT return is swapped to match.
    public async Task<bool> UpdateBusinessAsync(int businessId, BusinessFormModel form)
    {
        var business = businesses.FirstOrDefault(b => b.Id == businessId);
        if (business is null) return false;

        try
        {
            await db.From<BusinessRow>()
                .Where(x => x.Id == businessId)
                .Set(x => x.Name, form.Name.Trim())
                .Set(x => x.Kind, form.Kind)
                .Set(x => x.Regime, form.Regime)
                .Set(x => x.TaxType, form.TaxType)
                .Set(x => x.RdoCode, form.RdoCode.Trim())
                .Set(x => x.RdoName, form.RdoName.Trim())
                .Update();
        }
        catch (Exception)
        {
            Fail("We couldn’t save your changes. Please try again.");
            return false;
        }

        var taxTypeChanged = business.TaxType != form.TaxType;
        business.Name = form.Name.Trim();
        business.Kind = form.Kind;
        business.Regime = form.Regime;
        business.TaxType = form.TaxType;
        business.RdoCode = form.RdoCode.Trim();
        business.RdoName = form.RdoName.Trim();

        if (taxTypeChanged)
        {
            try
            {
                var outdated = deadlines
                    .Where(d => d.BusinessId == businessId && !d.IsFiled && d.FormCode is "2551Q" or "2550Q")
                    .ToList();
                foreach (var old in outdated)
                {
                    var id = old.Id;
                    await db.From<DeadlineRow>().Where(x => x.Id == id).Delete();
                    deadlines.Remove(old);
                }

                var replacement = StarterDeadlines.CreateBusinessTaxDeadline(business, Today, 0);
                if (replacement is not null)
                {
                    var inserted = await db.From<DeadlineRow>().Insert(ToRow(replacement, businessId));
                    deadlines.AddRange(inserted.Models.Select(ToDeadline));
                }
            }
            catch (Exception)
            {
                Fail("Saved, but we couldn’t update this business’s deadlines.");
            }
        }

        Changed?.Invoke();
        return true;
    }

    // ---------------------------------------------------------------- guide checklists
    // Progress is kept per business, since each business has its own steps.

    private static string StepKey(int businessId, string guideId, string stepId) => $"{businessId}:{guideId}:{stepId}";

    public bool IsStepDone(int businessId, string guideId, string stepId) =>
        doneSteps.Contains(StepKey(businessId, guideId, stepId));

    public async Task ToggleStepAsync(int businessId, string guideId, string stepId)
    {
        var key = StepKey(businessId, guideId, stepId);
        var wasDone = !doneSteps.Add(key);
        if (wasDone) doneSteps.Remove(key);
        Changed?.Invoke();

        try
        {
            if (wasDone)
            {
                await db.From<GuideProgressRow>()
                    .Filter("business_id", Constants.Operator.Equals, businessId)
                    .Filter("guide_id", Constants.Operator.Equals, guideId)
                    .Filter("step_id", Constants.Operator.Equals, stepId)
                    .Delete();
            }
            else
            {
                await db.From<GuideProgressRow>().Insert(new GuideProgressRow { BusinessId = businessId, GuideId = guideId, StepId = stepId });
            }
        }
        catch (Exception)
        {
            if (wasDone) doneSteps.Add(key); else doneSteps.Remove(key);
            Fail("We couldn’t save your progress. Please try again.");
        }
    }

    public async Task ResetGuideAsync(int businessId, string guideId)
    {
        var prefix = $"{businessId}:{guideId}:";
        var removed = doneSteps.Where(k => k.StartsWith(prefix)).ToList();
        foreach (var k in removed) doneSteps.Remove(k);
        Changed?.Invoke();

        try
        {
            await db.From<GuideProgressRow>()
                .Filter("business_id", Constants.Operator.Equals, businessId)
                .Filter("guide_id", Constants.Operator.Equals, guideId)
                .Delete();
        }
        catch (Exception)
        {
            foreach (var k in removed) doneSteps.Add(k);
            Fail("We couldn’t reset your progress. Please try again.");
        }
    }

    // ---------------------------------------------------------------- mapping

    private static Business ToBusiness(BusinessRow r) => new()
    {
        Id = (int)r.Id,
        Name = r.Name,
        Kind = r.Kind,
        Regime = r.Regime,
        TaxType = r.TaxType,
        RdoCode = r.RdoCode,
        RdoName = r.RdoName ?? "",
        AvatarClass = StarterDeadlines.AvatarPalette[Math.Abs(r.AvatarColor) % StarterDeadlines.AvatarPalette.Length],
    };

    private static Deadline ToDeadline(DeadlineRow r) => new()
    {
        Id = (int)r.Id,
        BusinessId = (int)r.BusinessId,
        FormCode = r.FormCode,
        Title = r.Title,
        Period = r.Period,
        DueDate = Mapping.ToDate(r.DueDate),
        AdjustmentNote = r.AdjustmentNote,
        IsFiled = r.IsFiled,
        FiledOn = r.FiledOn is { } filedOn ? Mapping.ToDate(filedOn) : null,
        Requirements = r.Requirements ?? new List<string>(),
    };

    private static DeadlineRow ToRow(Deadline d, long businessId) => new()
    {
        BusinessId = businessId,
        FormCode = d.FormCode,
        Title = d.Title,
        Period = d.Period,
        DueDate = Mapping.FromDate(d.DueDate),
        AdjustmentNote = d.AdjustmentNote,
        IsFiled = d.IsFiled,
        FiledOn = d.FiledOn is { } filedOn ? Mapping.FromDate(filedOn) : null,
        Requirements = d.Requirements,
    };
}
