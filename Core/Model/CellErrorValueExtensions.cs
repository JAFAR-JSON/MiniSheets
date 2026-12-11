namespace MiniSheets.Core.Model;

public static class CellErrorValueExtensions
{
    public static string ToString(this AstNode.Primary.Error ast)
        => ast switch
        {
            AstNode.Primary.Error.Generic => "#ERROR!",
            AstNode.Primary.Error.Name    => "#NAME?" ,
            AstNode.Primary.Error.Ref     => "#REF!"  ,
            AstNode.Primary.Error.Value   => "#VALUE!",
            AstNode.Primary.Error.DivBy0  => "#DIV/0!",
            AstNode.Primary.Error.Num     => "#NUM!"  ,
            AstNode.Primary.Error.Circ    => "#CIRC!" ,
            _ => throw new ArgumentException("AstNode.ToString() failed.")
        };

    public static string ToString(this CellValue.Error cellValue)
        => cellValue switch
        {
            CellValue.Error.Generic => "#ERROR!",
            CellValue.Error.Name    => "#NAME?" ,
            CellValue.Error.Ref     => "#REF!"  ,
            CellValue.Error.Value   => "#VALUE!",
            CellValue.Error.DivBy0  => "#DIV/0!",
            CellValue.Error.Num     => "#NUM!"  ,
            CellValue.Error.Circ    => "#CIRC!" ,
            _ => throw new ArgumentException("CellValue.ToString() failed.")
        };

    public static AstNode.Primary.Error? ToAstNodeError(this string str)
        => str switch
        {
            "#ERROR!" => new AstNode.Primary.Error.Generic (),
            "#NAME?"  => new AstNode.Primary.Error.Name    (),
            "#REF!"   => new AstNode.Primary.Error.Ref     (),
            "#VALUE!" => new AstNode.Primary.Error.Value   (),
            "#DIV/0!" => new AstNode.Primary.Error.DivBy0  (),
            "#NUM!"   => new AstNode.Primary.Error.Num     (),
            "#CIRC!"  => new AstNode.Primary.Error.Circ    (),
            _ => null
        };

    public static CellValue.Error? ToCellValueError(this string str)
        => str switch
        {
            "#ERROR!" => new CellValue.Error.Generic (),
            "#NAME?"  => new CellValue.Error.Name    (),
            "#REF!"   => new CellValue.Error.Ref     (),
            "#VALUE!" => new CellValue.Error.Value   (),
            "#DIV/0!" => new CellValue.Error.DivBy0  (),
            "#NUM!"   => new CellValue.Error.Num     (),
            "#CIRC!"  => new CellValue.Error.Circ    (),
            _ => null
        };

    public static CellValue.Error ToCellValueError(this AstNode ast)
        => ast switch
        {
            AstNode.Primary.Error.Generic => new CellValue.Error.Generic() ,
            AstNode.Primary.Error.Name    => new CellValue.Error.Name   () ,
            AstNode.Primary.Error.Ref     => new CellValue.Error.Ref    () ,
            AstNode.Primary.Error.Value   => new CellValue.Error.Value  () ,
            AstNode.Primary.Error.DivBy0  => new CellValue.Error.DivBy0 () ,
            AstNode.Primary.Error.Num     => new CellValue.Error.Num    () ,
            AstNode.Primary.Error.Circ    => new CellValue.Error.Circ   () ,
            _ => throw new ArgumentException("AstNode.ToCellValue() failed.")
        };

    public static AstNode.Primary.Error ToAstNodeError(this CellValue cellValue)
        => cellValue switch
        {
            CellValue.Error.Generic => new AstNode.Primary.Error.Generic () ,
            CellValue.Error.Name    => new AstNode.Primary.Error.Name    () ,
            CellValue.Error.Ref     => new AstNode.Primary.Error.Ref     () ,
            CellValue.Error.Value   => new AstNode.Primary.Error.Value   () ,
            CellValue.Error.DivBy0  => new AstNode.Primary.Error.DivBy0  () ,
            CellValue.Error.Num     => new AstNode.Primary.Error.Num     () ,
            CellValue.Error.Circ    => new AstNode.Primary.Error.Circ    () ,
            _ => throw new ArgumentException("CellValue.ToAstNode() failed.")
        };
}
