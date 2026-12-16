using OAuthAndIdentity.Dtos.Request;

namespace OAuthIdentity.Tests.TestData
{
    public class InvalidRegisterRequestClass : TheoryData<RegisterUserRequest>
    {
        public InvalidRegisterRequestClass()
        {
            Add(new RegisterUserRequest
            {
                Email = "",
                FirstName = "Test",
                LastName = "Test",
                Password = "Test@12345"
            });

            Add(new RegisterUserRequest
            {
                Email = "test@gmail.com",
                FirstName = "",
                LastName = "",
                Password = "Test@12345"
            });

            Add(new RegisterUserRequest
            {
                Email = "test@gmail.com",
                FirstName = "Test",
                LastName = "Test",
                Password = ""
            });

            Add(new RegisterUserRequest
            {
                Email = "test@gmail.com",
                FirstName = "Test",
                LastName = "Test",
                Password = "Password12345"
            });
        }
    }
}
