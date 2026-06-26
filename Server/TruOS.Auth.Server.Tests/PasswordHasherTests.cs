using TruOS.Auth.Server.Auth;
using Xunit;
public class PasswordHasherTests
{
    [Fact] public void Verify_TrueForCorrect() { var (h,s)=PasswordHasher.Hash("password1"); Assert.True(PasswordHasher.Verify("password1",h,s)); }
    [Fact] public void Verify_FalseForWrong() { var (h,s)=PasswordHasher.Hash("password1"); Assert.False(PasswordHasher.Verify("nope",h,s)); }
    [Fact] public void Hash_NotPlaintext_DifferentSalts() { var a=PasswordHasher.Hash("password1"); var b=PasswordHasher.Hash("password1"); Assert.NotEqual("password1",a.hash); Assert.NotEqual(a.salt,b.salt); }
    [Theory]
    [InlineData("a@b.co",true)][InlineData("nope",false)][InlineData("",false)]
    public void Email(string e,bool ok)=>Assert.Equal(ok,AuthValidation.IsValidEmail(e));
    [Theory][InlineData("12345678",true)][InlineData("short",false)]
    public void Pw(string p,bool ok)=>Assert.Equal(ok,AuthValidation.IsStrongEnough(p));
}
