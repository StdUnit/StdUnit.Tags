using StdUnit.Tags.S7;
using Xunit;

namespace StdUnit.Tags.Tests.Core.TagUnions;

public class TagUnionTryGetChildTests
{
    [Fact]
    public void TryGetChild_OnTag_ReturnsFalseAndNull()
    {
        var (cbnt, tag) = CreateCbntAndTag();
        cbnt.Children.Add(tag.TagName(), tag);
        var union = new TagUnion.TagUnit(tag);

        var found = union.TryGetChild("child", out var result);

        Assert.False(found);
        Assert.Null(result);
    }

    [Fact]
    public void TryGetChild_OnCbnt_ReturnsTag()
    {
        var (cbnt, tag) = CreateCbntAndTag();
        cbnt.Children.Add(tag.TagName(), tag);
        var union = new TagUnion.TagCbnt(cbnt);

        var found = union.TryGetChild(tag.TagName(), out var result);

        Assert.True(found);
        Assert.Same(tag, result!.AsTag());
    }

    [Fact]
    public void TryGetChild_OnGrp_ReturnsStoredUnion()
    {
        var grp = new TagGrp(new TagGrpDescriptor { Name = "root" }, channel: null);
        var child = new TagGrp(new TagGrpDescriptor { Name = "child" }, channel: null);
        grp.AddTag(child);
        var union = new TagUnion.TagGrp(grp);

        var found = union.TryGetChild("child", out var result);

        Assert.True(found);
        Assert.Same(grp.Children["child"], result);
    }

    [Fact]
    public void TryGetDescendant_WithExistingPath_ReturnsDeepTag()
    {
        var root = new TagGrp(new TagGrpDescriptor { Name = "root" }, channel: null);
        var child = new TagGrp(new TagGrpDescriptor { Name = "child" }, channel: null);
        var (cbnt, tag) = CreateCbntAndTag();
        cbnt.Children.Add(tag.TagName(), tag);
        root.AddTag(child);
        child.AddTag(cbnt);
        var union = new TagUnion.TagGrp(root);

        var found = union.TryGetDescendant($"child/cbnt/{tag.TagName()}", out var result);

        Assert.True(found);
        Assert.Same(tag, result!.AsTag());
    }

    [Theory]
    [InlineData("")]
    [InlineData("missing")]
    [InlineData("child/missing")]
    [InlineData("child/")]
    public void TryGetDescendant_WithInvalidPath_ReturnsFalseAndNull(string path)
    {
        var grp = new TagGrp(new TagGrpDescriptor { Name = "root" }, channel: null);
        grp.AddTag(new TagGrp(new TagGrpDescriptor { Name = "child" }, channel: null));

        var found = new TagUnion.TagGrp(grp).TryGetDescendant(path, out var result);

        Assert.False(found);
        Assert.Null(result);
    }

    private static (TestByteTagCbnt Cbnt, ITagCbntor Tag) CreateCbntAndTag()
    {
        var cbnt = new TestByteTagCbnt(new TagCbntDescriptor { Name = "cbnt" });
        var descriptor = new TagDescriptor
        {
            TagName = "tag",
            RawAddress = "0",
            TagKind = BuiltinTagKinds.BYTE,
            TagSize = 1,
        };
        return (cbnt, new S7ByteTagCbntor(descriptor, cbnt, 0));
    }
}
