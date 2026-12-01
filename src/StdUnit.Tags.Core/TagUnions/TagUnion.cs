using System.Diagnostics.CodeAnalysis;

namespace StdUnit.Tags;


/// <summary>
/// 节点联合： <see cref="ITag"/> | <see cref="ITagCbnt"/> | <see cref="ITagGrp"/> 
/// 封闭类型。
/// </summary>
public abstract record TagUnion
{
    /// <summary>
    /// 运行期缓存：解析后的访问模式（<see cref="TagAccessMode"/>）。<br/>
    /// <b>访问模式是配置期属性</b>——加载完成后再改 <c>Descriptor.AccessMode</c> 不会反映到这里，
    /// 需要重新加载项目。正因为它是配置期的，缓存才是安全的；命中时省掉逐级冒泡的接口跳转。
    /// </summary>
    internal TagAccessMode? CachedAccessMode;

    /// <summary>
    /// 接收一个访问者
    /// </summary>
    /// <param name="visitor"></param>
    public abstract void Accept(ITagUnionVisitor visitor);

    /// <summary>
    /// TagUnit
    /// </summary>
    /// <param name="Value"></param>
    public record TagUnit(ITag Value) : TagUnion
    {
        /// <inheritdoc/>
        public override void Accept(ITagUnionVisitor visitor)
        {
            visitor.Visit(this);
        }
    };

    /// <summary>
    /// TagCbnt
    /// </summary>
    /// <param name="Value"></param>
    public record TagCbnt(ITagCbnt Value) : TagUnion
    {
        /// <inheritdoc/>
        public override void Accept(ITagUnionVisitor visitor)
        {
            visitor.Visit(this);
        }
    }

    /// <summary>
    /// TagGrp
    /// </summary>
    /// <param name="Value"></param>
    public record TagGrp(ITagGrp Value) : TagUnion
    {
        /// <inheritdoc/>
        public override void Accept(ITagUnionVisitor visitor)
        {
            visitor.Visit(this);
        }
    }

    /// <summary>
    /// 把自身映射到类型T
    /// </summary>
    /// <typeparam name="T"></typeparam>
    /// <param name="handleTagUnit"></param>
    /// <param name="handleTagCbnt"></param>
    /// <param name="handleTagGrp"></param>
    /// <returns></returns>
    /// <exception cref="NotImplementedException"></exception>
    public T Map<T>(Func<ITag, T> handleTagUnit, Func<ITagCbnt, T> handleTagCbnt, Func<ITagGrp, T> handleTagGrp) => this switch
    {
        TagUnit(ITag Value) => handleTagUnit(Value),
        TagCbnt(ITagCbnt Value) => handleTagCbnt(Value),
        TagGrp(ITagGrp Value) => handleTagGrp(Value),
        _ => throw new NotImplementedException($"unknown types: {this.GetType()}")
    };


    #region Child
    /// <summary>
    /// 以指定的子节点名称，获取直接子节点。<br/>
    /// 如果自身是一个<see cref="ITag"/>节点，表明自身没有子节点，会直接抛出异常；<br/>
    /// 如果相应的子节点不存在，也会抛出异常<br/>
    /// </summary>
    /// <param name="tagName"></param>
    /// <returns></returns>
    /// <exception cref="InvalidOperationException">当前节点是叶测点，本身没有子节点</exception>
    /// <exception cref="KeyNotFoundException">指定的子测点名不存在</exception>
    public TagUnion this[string tagName]
    {
        get => this.Map(
            tagunit => throw new InvalidOperationException($"Tag(Name={tagunit.TagName()} has not child) "),
            tagcbnt => new TagUnit(tagcbnt[tagName]),
            taggrp => taggrp[tagName]
            );
    }


    /// <summary>
    /// 尝试获取指定名称的直接子节点，如果存在则返回true，并通过参数返回子节点；
    /// 否则返回false。
    /// </summary>
    /// <param name="tagName"></param>
    /// <param name="tu"></param>
    /// <returns></returns>
    public bool TryGetChild(string tagName, [NotNullWhen(true)] out TagUnion? tu)
    {
        if (string.IsNullOrEmpty(tagName))
        {
            tu = null;
            return false;
        }

        switch (this)
        {
            case TagUnit:
                tu = null;
                return false;

            case TagCbnt cbntUnion:
                if (!cbntUnion.Value.TryGetChild(tagName, out var cbntor))
                {
                    tu = null;
                    return false;
                }

                tu = new TagUnit(cbntor);
                return true;

            case TagGrp grpUnion:
                return grpUnion.Value.TryGetChild(tagName, out tu);

            default:
                throw new NotImplementedException($"unknown types: {this.GetType()}");
        }
    }

    /// <summary>
    /// 尝试以路径获取子孙节点，例如：<c>tagGrp1/tagGrp2/tagCbnt1</c>。<br/>
    /// 如果路径为空、格式无效或节点不存在，则返回 false。
    /// </summary>
    public bool TryGetDescendant(string path, [NotNullWhen(true)] out TagUnion? tu)
    {
        if (string.IsNullOrEmpty(path))
        {
            tu = null;
            return false;
        }

        var current = this;
        foreach (var segment in path.Split('/'))
        {
            if (!current.TryGetChild(segment, out var child))
            {
                tu = null;
                return false;
            }

            current = child;
        }

        tu = current;
        return true;
    }
    #endregion
}
