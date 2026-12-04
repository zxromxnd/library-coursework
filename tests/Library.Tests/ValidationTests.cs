using Library.Api.Services;
using Xunit;
namespace Library.Tests;
public class ValidationTests
{
    [Theory][InlineData(null)][InlineData("")][InlineData("   ")][InlineData("123456")]
    public void Invalid_text(string? text) => Assert.Throws<DomainException>(() => Validation.Text(text,"test",5));
    [Fact] public void Trim_text() => Assert.Equal("abc", Validation.Text(" abc ","test",5));
    [Theory][InlineData(0,20)][InlineData(1,0)][InlineData(1,101)][InlineData(1000001,1)]
    public void Invalid_page(int page,int size) => Assert.Throws<DomainException>(() => Validation.Page(page,size));
    [Fact] public void Invalid_issue()
    {
        var day = new DateOnly(2026,11,1);
        foreach (var request in new IssueRequest[] {new(0,[1],day,day),new(1,[],day,day),new(1,[1,1],day,day),new(1,[-1],day,day),new(1,[1],day,day.AddDays(-1))})
            Assert.Throws<DomainException>(() => Validation.Issue(request));
    }
}
