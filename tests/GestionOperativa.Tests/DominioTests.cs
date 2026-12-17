using GestionOperativa.Domain.Common;
using GestionOperativa.Domain.Entities;
using GestionOperativa.Domain.Enums;

namespace GestionOperativa.Tests;

public class ProductoTests
{
    private static Producto NuevoProducto(int stockMinimo = 5)
        => new("ARR-001", "Arroz 1 kg", TipoItem.Producto, "kg", 1.25m, stockMinimo);

    [Fact]
    public void Crear_NormalizaElCodigoAMayusculas()
    {
        var producto = new Producto("  arr-001 ", "Arroz", TipoItem.Producto, "kg", 1m, 0);

        Assert.Equal("ARR-001", producto.Codigo);
    }

    [Fact]
    public void Crear_ConPrecioNegativo_LanzaArgumentException()
    {
        Assert.Throws<ArgumentException>(
            () => new Producto("A-1", "Arroz", TipoItem.Producto, "kg", -1m, 0));
    }

    [Fact]
    public void AumentarStock_SumaLaCantidad()
    {
        var producto = NuevoProducto();

        producto.AumentarStock(10);

        Assert.Equal(10, producto.StockActual);
    }

    [Fact]
    public void DisminuirStock_ConStockSuficiente_Descuenta()
    {
        var producto = NuevoProducto();
        producto.AumentarStock(10);

        producto.DisminuirStock(4);

        Assert.Equal(6, producto.StockActual);
    }

    [Fact]
    public void DisminuirStock_SinStockSuficiente_LanzaDomainException()
    {
        var producto = NuevoProducto();
        producto.AumentarStock(3);

        var ex = Assert.Throws<DomainException>(() => producto.DisminuirStock(4));

        Assert.Contains("Stock insuficiente", ex.Message);
        Assert.Equal(3, producto.StockActual);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-5)]
    public void AumentarStock_ConCantidadNoPositiva_LanzaArgumentException(int cantidad)
    {
        var producto = NuevoProducto();

        Assert.Throws<ArgumentException>(() => producto.AumentarStock(cantidad));
    }

    [Theory]
    [InlineData(10, 5, false)]
    [InlineData(5, 5, true)]
    [InlineData(0, 5, true)]
    public void BajoMinimo_SeCalculaConElStockMinimo(int stock, int minimo, bool esperado)
    {
        var producto = NuevoProducto(minimo);
        if (stock > 0) producto.AumentarStock(stock);

        Assert.Equal(esperado, producto.BajoMinimo);
    }

    [Fact]
    public void AjustarStock_ConValorNegativo_LanzaArgumentException()
    {
        var producto = NuevoProducto();

        Assert.Throws<ArgumentException>(() => producto.AjustarStock(-1));
    }
}

public class FacturaTests
{
    private static Producto ProductoConStock(int stock, decimal precio = 10m)
    {
        var producto = new Producto("P-1", "Producto de prueba", TipoItem.Producto, "unidad", precio, 1);
        producto.AumentarStock(stock);
        return producto;
    }

    [Fact]
    public void Totales_SeCalculanConElIva()
    {
        var factura = new Factura("F-000001", 1, 1, 15m);
        factura.AgregarDetalle(ProductoConStock(10, 10m), 3);

        Assert.Equal(30m, factura.Subtotal);
        Assert.Equal(4.50m, factura.Iva);
        Assert.Equal(34.50m, factura.Total);
    }

    [Fact]
    public void AgregarDetalle_DescuentaElStockDelProducto()
    {
        var producto = ProductoConStock(10);
        var factura = new Factura("F-000001", 1, 1, 15m);

        factura.AgregarDetalle(producto, 4);

        Assert.Equal(6, producto.StockActual);
        Assert.Single(factura.Detalles);
    }

    [Fact]
    public void AgregarDetalle_SinStock_LanzaDomainException()
    {
        var producto = ProductoConStock(2);
        var factura = new Factura("F-000001", 1, 1, 15m);

        Assert.Throws<DomainException>(() => factura.AgregarDetalle(producto, 5));
        Assert.Empty(factura.Detalles);
    }

    [Fact]
    public void AgregarDetalle_ConInsumo_LanzaDomainException()
    {
        var insumo = new Producto("I-1", "Bolsas", TipoItem.Insumo, "paquete", 0m, 1);
        insumo.AumentarStock(10);
        var factura = new Factura("F-000001", 1, 1, 15m);

        Assert.Throws<DomainException>(() => factura.AgregarDetalle(insumo, 1));
    }

    [Fact]
    public void Anular_DosVeces_LanzaDomainException()
    {
        var factura = new Factura("F-000001", 1, 1, 15m);
        factura.Anular("Error de digitación");

        Assert.True(factura.Anulada);
        Assert.Equal("Error de digitación", factura.MotivoAnulacion);
        Assert.Throws<DomainException>(() => factura.Anular("Otra vez"));
    }

    [Theory]
    [InlineData(10.00, 15, 1.50)]
    [InlineData(1.25, 15, 0.19)]
    [InlineData(0, 15, 0)]
    public void CalcularIva_RedondeaADosDecimales(double subtotal, double porcentaje, double esperado)
    {
        var iva = Factura.CalcularIva((decimal)subtotal, (decimal)porcentaje);

        Assert.Equal((decimal)esperado, iva);
    }
}
