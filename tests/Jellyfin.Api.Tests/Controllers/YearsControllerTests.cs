using System.Collections.Generic;
using System.Security.Claims;
using Jellyfin.Api.Constants;
using Jellyfin.Api.Controllers;
using Jellyfin.Data.Enums;
using Jellyfin.Database.Implementations.Entities;
using Jellyfin.Database.Implementations.Enums;
using MediaBrowser.Controller.Dto;
using MediaBrowser.Controller.Entities;
using MediaBrowser.Controller.Entities.Movies;
using MediaBrowser.Controller.Library;
using MediaBrowser.Model.Dto;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Moq;
using Xunit;

namespace Jellyfin.Api.Tests.Controllers;

public class YearsControllerTests
{
    private delegate IReadOnlyList<BaseItem> GetRecursiveChildren(User user, InternalItemsQuery query, out int totalCount);

    [Fact]
    public void GetYears_ForUser_CountsYearsNotItems()
    {
        var user = new User("test", "auth-provider", "reset-provider");
        BaseItem[] movies = [new Movie { ProductionYear = 2001 }, new Movie { ProductionYear = 2001 }, new Movie { ProductionYear = 2002 }];

        var folder = new Mock<Folder>();
        folder.Setup(f => f.IsFolder).Returns(true);
        folder.Setup(f => f.GetRecursiveChildren(user, It.IsAny<InternalItemsQuery>(), out It.Ref<int>.IsAny))
            .Returns(new GetRecursiveChildren((User _, InternalItemsQuery _, out int totalCount) =>
            {
                totalCount = movies.Length;
                return movies;
            }));

        var userManager = new Mock<IUserManager>();
        userManager.Setup(u => u.GetUserById(user.Id)).Returns(user);

        var libraryManager = new Mock<ILibraryManager>();
        libraryManager.Setup(l => l.GetParentItem(null, user.Id)).Returns(folder.Object);
        libraryManager.Setup(l => l.GetYear(It.IsAny<int>())).Returns((int year) => new Year { ProductionYear = year });
        libraryManager.Setup(l => l.Sort(It.IsAny<IEnumerable<BaseItem>>(), user, It.IsAny<IEnumerable<(ItemSortBy, SortOrder)>>()))
            .Returns((IEnumerable<BaseItem> items, User _, IEnumerable<(ItemSortBy, SortOrder)> _) => items);

        var dtoService = new Mock<IDtoService>();
        dtoService.Setup(d => d.GetItemByNameDto(It.IsAny<BaseItem>(), It.IsAny<DtoOptions>(), It.IsAny<List<BaseItem>>(), user))
            .Returns(() => new BaseItemDto());

        var identity = new ClaimsIdentity([new Claim(InternalClaimTypes.UserId, user.Id.ToString("N"))]);
        var controller = new YearsController(libraryManager.Object, userManager.Object, dtoService.Object)
        {
            ControllerContext = new ControllerContext { HttpContext = new DefaultHttpContext { User = new ClaimsPrincipal(identity) } }
        };

        var result = controller.GetYears(null, 1, [], null, [], [], [], [], [], null, null, [], null).Value;

        Assert.NotNull(result);
        Assert.Single(result.Items);
        Assert.Equal(2, result.TotalRecordCount);
    }
}
