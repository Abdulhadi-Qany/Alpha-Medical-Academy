using AlphaMedicalAcademy.Server.Configuration;
using AlphaMedicalAcademy.Server.Data;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;

namespace AlphaMedicalAcademy.Server.Services.Financial;

public sealed class InvoiceService(
    ApplicationDbContext dbContext,
    IOptions<FinancialOptions> financialOptions,
    IOptions<AlphaMedicalAcademy.Server.Configuration.PaymentOptions> paymentOptions)
{
    private readonly FinancialOptions _financial = financialOptions.Value;
    private readonly PaymentOptions _payment = paymentOptions.Value;

    public async Task<Invoice> GenerateFromOrderAsync(PaymentOrder order, CancellationToken cancellationToken)
    {
        if (order.Status != OrderStatus.Completed)
            throw new InvalidOperationException("Cannot generate invoice for incomplete order.");

        var existing = await dbContext.Invoices
            .FirstOrDefaultAsync(i => i.PaymentReference == order.OrderNumber, cancellationToken);
        if (existing is not null) return existing;

        var invoiceNumber = await GenerateInvoiceNumberAsync(cancellationToken);
        var dueDate = DateTimeOffset.UtcNow.AddDays(_financial.InvoiceDueDays);

        var invoice = new Invoice
        {
            Id = Guid.NewGuid(),
            InvoiceNumber = invoiceNumber,
            StudentUserId = order.StudentUserId,
            OrganizationId = order.CampaignId, // Reusing for org if applicable
            InvoiceDateUtc = DateTimeOffset.UtcNow,
            DueDateUtc = dueDate,
            Status = InvoiceStatus.Issued,
            Currency = order.Currency,
            Subtotal = order.Items.Sum(i => i.UnitPrice * i.Quantity),
            DiscountAmount = order.DiscountAmount,
            TaxAmount = order.TaxAmount,
            TotalAmount = order.TotalAmount,
            PaidAmount = order.TotalAmount,
            PaymentReference = order.OrderNumber,
            CreatedAtUtc = DateTimeOffset.UtcNow,
            UpdatedAtUtc = DateTimeOffset.UtcNow,
            Lines = order.Items.Select((item, index) => new InvoiceLine
            {
                Id = Guid.NewGuid(),
                ItemType = item.ItemType,
                CourseId = item.CourseId,
                MembershipPlanId = item.MembershipPlanId,
                Description = item.Description,
                Quantity = item.Quantity,
                UnitPrice = item.UnitPrice,
                DiscountAmount = item.DiscountAmount,
                LineTotal = item.LineTotal,
                SortOrder = index
            }).ToList()
        };

        dbContext.Invoices.Add(invoice);
        await dbContext.SaveChangesAsync(cancellationToken);
        return invoice;
    }

    public async Task<Invoice?> GetByNumberAsync(string invoiceNumber, CancellationToken cancellationToken)
        => await dbContext.Invoices
            .Include(i => i.Lines)
                .ThenInclude(l => l.Course)
            .Include(i => i.Lines)
                .ThenInclude(l => l.MembershipPlan)
            .Include(i => i.Student)
            .Include(i => i.Organization)
            .Include(i => i.Refunds)
                .ThenInclude(r => r.Lines)
            .FirstOrDefaultAsync(i => i.InvoiceNumber == invoiceNumber, cancellationToken);

    public async Task<Invoice?> GetByIdAsync(Guid id, CancellationToken cancellationToken)
        => await dbContext.Invoices
            .Include(i => i.Lines)
                .ThenInclude(l => l.Course)
            .Include(i => i.Lines)
                .ThenInclude(l => l.MembershipPlan)
            .Include(i => i.Student)
            .Include(i => i.Organization)
            .Include(i => i.Refunds)
                .ThenInclude(r => r.Lines)
            .FirstOrDefaultAsync(i => i.Id == id, cancellationToken);

    public async Task<List<Invoice>> ListAsync(InvoiceListFilter filter, CancellationToken cancellationToken)
    {
        var query = dbContext.Invoices
            .Include(i => i.Student)
            .Include(i => i.Organization)
            .AsQueryable();

        if (filter.StudentId.HasValue) query = query.Where(i => i.StudentUserId == filter.StudentId.Value);
        if (filter.OrganizationId.HasValue) query = query.Where(i => i.OrganizationId == filter.OrganizationId.Value);
        if (filter.Status.HasValue) query = query.Where(i => i.Status == filter.Status.Value);
        if (filter.FromDate.HasValue) query = query.Where(i => i.InvoiceDateUtc >= filter.FromDate.Value);
        if (filter.ToDate.HasValue) query = query.Where(i => i.InvoiceDateUtc <= filter.ToDate.Value);
        if (!string.IsNullOrWhiteSpace(filter.Search)) query = query.Where(i => i.InvoiceNumber.Contains(filter.Search!) || i.Student!.Email.Contains(filter.Search!));

        return await query
            .OrderByDescending(i => i.InvoiceDateUtc)
            .Skip((filter.Page - 1) * filter.PageSize)
            .Take(filter.PageSize)
            .ToListAsync(cancellationToken);
    }

    public async Task<int> CountAsync(InvoiceListFilter filter, CancellationToken cancellationToken)
    {
        var query = dbContext.Invoices.AsQueryable();

        if (filter.StudentId.HasValue) query = query.Where(i => i.StudentUserId == filter.StudentId.Value);
        if (filter.OrganizationId.HasValue) query = query.Where(i => i.OrganizationId == filter.OrganizationId.Value);
        if (filter.Status.HasValue) query = query.Where(i => i.Status == filter.Status.Value);
        if (filter.FromDate.HasValue) query = query.Where(i => i.InvoiceDateUtc >= filter.FromDate.Value);
        if (filter.ToDate.HasValue) query = query.Where(i => i.InvoiceDateUtc <= filter.ToDate.Value);
        if (!string.IsNullOrWhiteSpace(filter.Search)) query = query.Where(i => i.InvoiceNumber.Contains(filter.Search!) || i.Student!.Email.Contains(filter.Search!));

        return await query.CountAsync(cancellationToken);
    }

    public async Task UpdateStatusAsync(Guid id, InvoiceStatus status, CancellationToken cancellationToken)
    {
        var invoice = await dbContext.Invoices.FirstOrDefaultAsync(i => i.Id == id, cancellationToken)
            ?? throw new InvalidOperationException("Invoice not found.");
        invoice.Status = status;
        invoice.UpdatedAtUtc = DateTimeOffset.UtcNow;
        await dbContext.SaveChangesAsync(cancellationToken);
    }

    private async Task<string> GenerateInvoiceNumberAsync(CancellationToken cancellationToken)
    {
        var prefix = _financial.InvoiceNumberPrefix;
        var length = _financial.InvoiceNumberLength;
        var numbers = await dbContext.Invoices
            .Where(i => i.InvoiceNumber.StartsWith(prefix))
            .Select(i => i.InvoiceNumber.Substring(prefix.Length))
            .ToListAsync(cancellationToken);

        long maxNumber = 0;
        foreach (var s in numbers)
        {
            if (long.TryParse(s, out var parsed) && parsed > maxNumber)
                maxNumber = parsed;
        }

        var next = maxNumber + 1;
        var format = "D" + length;
        return $"{prefix}{next.ToString(format)}";
    }
}

public sealed record InvoiceListFilter(
    Guid? StudentId = null,
    Guid? OrganizationId = null,
    InvoiceStatus? Status = null,
    DateTimeOffset? FromDate = null,
    DateTimeOffset? ToDate = null,
    string? Search = null,
    int Page = 1,
    int PageSize = 20);