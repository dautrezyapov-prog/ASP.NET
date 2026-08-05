using AwesomeAssertions;
using Bogus;
using Bogus.DataSets;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Moq;
using PromoCodeFactory.Core.Abstractions.Repositories;
using PromoCodeFactory.Core.Domain.Administration;
using PromoCodeFactory.Core.Domain.PromoCodeManagement;
using PromoCodeFactory.Core.Exceptions;
using PromoCodeFactory.WebHost.Controllers;
using PromoCodeFactory.WebHost.Models.PromoCodes;
using Soenneker.Utils.AutoBogus;
using System.Linq.Expressions;

namespace PromoCodeFactory.UnitTests.WebHost.Controllers.PromoCodes;

public class CreateTests
{

    private readonly Mock<IRepository<PromoCode>> _promoCodesRepositoryMock;
    private readonly Mock<IRepository<Customer>> _customersRepositoryMock;
    private readonly Mock<IRepository<CustomerPromoCode>> _customerPromoCodesRepositoryMock;
    private readonly Mock<IRepository<Partner>> _partnersRepositoryMock;
    private readonly Mock<IRepository<Preference>> _preferencesRepositoryMock;
    private readonly PromoCodesController _sut;

    public CreateTests()
    {
        _promoCodesRepositoryMock = new Mock<IRepository<PromoCode>>();
        _customersRepositoryMock = new Mock<IRepository<Customer>>();
        _customerPromoCodesRepositoryMock = new Mock<IRepository<CustomerPromoCode>>();
        _partnersRepositoryMock = new Mock<IRepository<Partner>>();
        _preferencesRepositoryMock = new Mock<IRepository<Preference>>();

        _sut = new PromoCodesController(
                                        _promoCodesRepositoryMock.Object,
                                        _customersRepositoryMock.Object,
                                        _customerPromoCodesRepositoryMock.Object,
                                        _partnersRepositoryMock.Object,
                                        _preferencesRepositoryMock.Object
                                        );
    }

    [Fact]
    public async Task Create_WhenPartnerNotFound_ReturnsNotFound()
    {
        // Arrange
        var partnerId = Guid.NewGuid();
        var preferenceId = Guid.NewGuid();
        _partnersRepositoryMock
            .Setup(r => r.GetById(partnerId, true, It.IsAny<CancellationToken>()))
            .ReturnsAsync((Partner?)null);

        var request = CreatePromoCodeRequest(partnerId, preferenceId);

        // Act
        var result = await _sut.Create(request, CancellationToken.None);

        // Assert
        result.Result.Should().BeOfType<NotFoundObjectResult>()
            .Which.Value.Should().BeOfType<ProblemDetails>()
            .Which.Detail.Should().Contain(request.PartnerId.ToString());

        _promoCodesRepositoryMock.Verify(
          r => r.Add(It.IsAny<PromoCode>(), It.IsAny<CancellationToken>()),
          Times.Never);
    }

    [Fact]
    public async Task Create_WhenPreferenceNotFound_ReturnsNotFound()
    {
        // Arrange
        var partnerId = Guid.NewGuid();
        var preferenceId = Guid.NewGuid();
        var request = CreatePromoCodeRequest(partnerId, preferenceId);
        var partner = CreatePartner(partnerId, hasNotCanceledLimit: false);

        _partnersRepositoryMock
            .Setup(r => r.GetById(partnerId, true, It.IsAny<CancellationToken>()))
            .ReturnsAsync(partner);

        _preferencesRepositoryMock
            .Setup(r => r.GetById(preferenceId, true, It.IsAny<CancellationToken>()))
            .ReturnsAsync((Preference?)null);

        // Act
        var result = await _sut.Create(request, CancellationToken.None);

        // Assert
        result.Result.Should().BeOfType<NotFoundObjectResult>()
            .Which.Value.Should().BeOfType<ProblemDetails>()
            .Which.Detail.Should().Contain(request.PreferenceId.ToString());

        _promoCodesRepositoryMock.Verify(
            r => r.Add(It.IsAny<PromoCode>(), It.IsAny<CancellationToken>()),
            Times.Never);

    }

    [Fact]
    public async Task Create_WhenNoActiveLimit_ReturnsUnprocessableEntity()
    {
        // Arrange
        var partnerId = Guid.NewGuid();
        var preferenceId = Guid.NewGuid();
        var partner = CreatePartner(partnerId, hasNotCanceledLimit: false);
        var preference = CreatePreference(preferenceId);
        var request = CreateRequest(partnerId, preferenceId);
        _partnersRepositoryMock
            .Setup(r => r.GetById(partnerId, It.IsAny<bool>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(partner);
        _preferencesRepositoryMock
            .Setup(r => r.GetById(preferenceId, It.IsAny<bool>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(preference);
        _customersRepositoryMock
            .Setup(r => r.GetWhere(It.IsAny<Expression<Func<Customer, bool>>>(), It.IsAny<bool>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(CreateCustomerSet(preference).ToArray());

        // Act
        var result = await _sut.Create(request, CancellationToken.None);

        // Assert
        result?.Result.Should().BeOfType<ObjectResult>()
            .Which.StatusCode.Should().Be(StatusCodes.Status422UnprocessableEntity);

        result?.Result.Should().BeOfType<ObjectResult>()
            .Which.Value.Should().BeOfType<ProblemDetails>()
            .Which.Title.Should().Be("No active limit");

        _promoCodesRepositoryMock.Verify(
            r => r.Add(It.IsAny<PromoCode>(), It.IsAny<CancellationToken>()),
            Times.Never);
    }

    [Fact]
    public async Task Create_WhenLimitExceeded_ReturnsUnprocessableEntity()
    {
        // Arrange
        var partnerId = Guid.NewGuid();
        var preferenceId = Guid.NewGuid();
        var partner = CreatePartner(partnerId, hasNotCanceledLimit: false);
        var preference = CreatePreference(preferenceId);
        var request = CreatePromoCodeRequest(partnerId, preferenceId);

        _partnersRepositoryMock
            .Setup(r => r.GetById(partnerId, It.IsAny<bool>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(partner);
        _preferencesRepositoryMock
            .Setup(r => r.GetById(preferenceId, It.IsAny<bool>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(preference);
        _customersRepositoryMock
            .Setup(r => r.GetWhere(It.IsAny<Expression<Func<Customer, bool>>>(), It.IsAny<bool>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(CreateCustomerSet(preference).ToArray());

        // Act
        var result = await _sut.Create(request, CancellationToken.None);

        // Assert
        result.Result.Should().BeOfType<ObjectResult>()
            .Which.StatusCode.Should().Be(StatusCodes.Status422UnprocessableEntity);

        result.Result.Should().BeOfType<ObjectResult>()
            .Which.Value.Should().BeOfType<ProblemDetails>();

        _promoCodesRepositoryMock.Verify(
            r => r.Add(It.IsAny<PromoCode>(), It.IsAny<CancellationToken>()),
            Times.Never);
    }

    [Fact]
    public async Task Create_WhenValidRequest_ReturnsCreatedAndIncrementsIssuedCount()
    {

        // Arrange
        var partnerId = Guid.NewGuid();
        var preferenceId = Guid.NewGuid();
        var partner = CreatePartner(partnerId);
        var preference = CreatePreference(preferenceId);
        var request = CreateRequest(partnerId, preferenceId);
        PromoCode? capturedPromoCode = null;
        _partnersRepositoryMock
            .Setup(r => r.GetById(partnerId, It.IsAny<bool>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(partner);
        _preferencesRepositoryMock
            .Setup(r => r.GetById(preferenceId, It.IsAny<bool>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(preference);
        _customersRepositoryMock
            .Setup(r => r.GetWhere(It.IsAny<Expression<Func<Customer, bool>>>(), It.IsAny<bool>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(CreateCustomerSet(preference).ToArray());
        _promoCodesRepositoryMock
            .Setup(r => r.Add(It.IsAny<PromoCode>(), It.IsAny<CancellationToken>()))
            .Callback<PromoCode, CancellationToken>((pc, _) => capturedPromoCode = pc)
            .Returns(Task.CompletedTask);

         // Act
         var result = await _sut.Create(request, CancellationToken.None);

         // Assert
         capturedPromoCode.Should().NotBeNull();
         result.Result.Should().BeOfType<CreatedAtActionResult>();

         var actionResult = result.Result.Should().BeOfType<CreatedAtActionResult>().Subject;

         actionResult.ActionName.Should().Be(nameof(_sut.GetById));
         actionResult.RouteValues.Should().ContainKey("id").WhoseValue.Should().Be(capturedPromoCode.Id);
         actionResult.Value.Should().BeOfType<PromoCodeShortResponse>();
    }

    private PromoCodeCreateRequest CreatePromoCodeRequest(Guid partnerId, Guid preferenceId)
    {
        return new AutoFaker<PromoCodeCreateRequest>()
          .RuleFor(r => r.PartnerId, partnerId)
          .RuleFor(r => r.PreferenceId, preferenceId)
          .RuleFor(r => r.BeginDate, _ => DateTimeOffset.UtcNow)
          .RuleFor(r => r.EndDate, f => f.Date.FutureOffset())
          .Generate();
    }

    private Partner CreatePartner(Guid id, bool hasNotCanceledLimit = true, bool hasNotReachedLimit = true)
    {
        var faker = new Faker();
        var gender = (Name.Gender)faker.Random.Int(0, 1);

        var role = new AutoFaker<Role>()
            .RuleFor(r => r.Name, _ => "PartnerManager")
            .RuleFor(r => r.Description, _ => "Партнерский менеджер")
            .Generate();

        var manager = new AutoFaker<Employee>()
            .RuleFor(e => e.FirstName, f => f.Name.FirstName(gender))
            .RuleFor(e => e.LastName, f => f.Name.LastName(gender))
            .RuleFor(e => e.Email, (f, p) => f.Internet.Email(p.FirstName, p.LastName, "example.com", $"{f.UniqueIndex}"))
            .RuleFor(e => e.Role, _ => role)
            .Generate();

        var createdAt = faker.Date.PastOffset();
        var fakerLimit = new AutoFaker<PartnerPromoCodeLimit>();
        fakerLimit
            .RuleFor(l => l.CreatedAt, _ => createdAt)
            .RuleFor(l => l.EndAt, f => f.Date.FutureOffset())
            .RuleFor(l => l.CanceledAt, f => null)
            .RuleFor(l => l.Limit, f => f.Random.Int(10, 100_000_000))
            .RuleFor(l => l.IssuedCount, (f, l) => f.Random.Int(0, max: l.Limit - 1));

        if (!hasNotReachedLimit)
        {
            fakerLimit
                .RuleFor(l => l.Limit, _ => faker.Random.Int(10, 100))
                .RuleFor(l => l.IssuedCount, (f, l) => l.Limit + f.Random.Int(0, 2));
        }

        if (!hasNotCanceledLimit)
        {
            fakerLimit
                .RuleFor(l => l.CanceledAt, f => f.Date.BetweenOffset(createdAt, DateTimeOffset.Now));
        }

        var limit = fakerLimit
            .Generate();

        return new AutoFaker<Partner>()
            .RuleFor(p => p.Id, _ => id)
            .RuleFor(p => p.Name, f => f.Company.CompanyName())
            .RuleFor(p => p.IsActive, _ => true)
            .RuleFor(p => p.Manager, _ => manager)
            .RuleFor(p => p.PartnerLimits, _ => [limit])
            .Generate();
    }

     private PromoCodeCreateRequest CreateRequest(Guid partnerId, Guid preferenceId)
        => new AutoFaker<PromoCodeCreateRequest>()
            .RuleFor(r => r.PartnerId, partnerId)
            .RuleFor(r => r.PreferenceId, preferenceId)
            .RuleFor(r => r.BeginDate, _ => DateTimeOffset.UtcNow)
            .RuleFor(r => r.EndDate, f => f.Date.FutureOffset())
            .Generate();

     private Preference CreatePreference(Guid id)
         => new AutoFaker<Preference>()
             .RuleFor(p => p.Id, _ => id)
             .RuleFor(p => p.Name, f => f.Lorem.Sentence(4, 2))
             .RuleFor(p => p.Customers, _ => [])
             .Generate();

     private ICollection<Customer> CreateCustomerSet(Preference preference)
         => new AutoFaker<Customer>()
             .RuleFor(c => c.Id, _ => Guid.NewGuid())
             .RuleFor(c => c.Preferences, _ => [preference])
             .RuleFor(c => c.CustomerPromoCodes, _ => [])
             .GenerateBetween(1, 5);
}
