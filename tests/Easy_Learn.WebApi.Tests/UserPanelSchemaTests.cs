using Easy_Learn.Domain.Entities;

namespace Easy_Learn.WebApi.Tests;

public class UserPanelSchemaTests
{
    [Fact]
    public void UserEntity_HasNullableAvatar_And_NotificationEntity_DefaultsIsReadFalse()
    {
        var user = new UserEntity { Full_Name = "تست", UserName = "u1", Email = "u1@test.local" };
        var notification = new NotificationEntity { Title = "T", Message = "M", UserId = "u1" };

        Assert.Null(user.Avatar);
        Assert.False(notification.IsRead);
    }
}
