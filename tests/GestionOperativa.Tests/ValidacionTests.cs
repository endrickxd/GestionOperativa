using GestionOperativa.Application.Features.Facturas;
using GestionOperativa.Application.Features.Productos;
using GestionOperativa.Application.Features.Usuarios;
using GestionOperativa.Domain.Enums;

namespace GestionOperativa.Tests;

public class ValidacionTests
{
    [Theory]
    [InlineData("corta1A", false)]          // menos de 8 caracteres
    [InlineData("sinmayuscula1", false)]
    [InlineData("SINMINUSCULA1", false)]
    [InlineData("SinNumeroAqui", false)]
    [InlineData("Valida123", true)]
    public void CrearUsuario_ValidaLasReglasDeContrasena(string password, bool esValida)
    {
        var request = new CrearUsuarioRequest("Ana Torres", "ana@correo.com", password, RolUsuario.Operador);

        var resultado = new CrearUsuarioRequestValidator().Validate(request);

        Assert.Equal(esValida, resultado.IsValid);
    }

    [Fact]
    public void CrearProducto_UnProductoALaVentaNecesitaPrecioMayorACero()
    {
        var request = new CrearProductoRequest("ARR-001", "Arroz", null, TipoItem.Producto, "kg", 0m, 5);

        var resultado = new CrearProductoRequestValidator().Validate(request);

        Assert.False(resultado.IsValid);
    }

    [Fact]
    public void CrearProducto_UnInsumoPuedeTenerPrecioCero()
    {
        var request = new CrearProductoRequest("BOL-001", "Bolsas", null, TipoItem.Insumo, "paquete", 0m, 5);

        var resultado = new CrearProductoRequestValidator().Validate(request);

        Assert.True(resultado.IsValid);
    }

    [Fact]
    public void CrearProducto_RechazaCodigosConCaracteresEspeciales()
    {
        var request = new CrearProductoRequest("AR R#1", "Arroz", null, TipoItem.Producto, "kg", 1m, 5);

        var resultado = new CrearProductoRequestValidator().Validate(request);

        Assert.False(resultado.IsValid);
    }

    [Fact]
    public void CrearFactura_RechazaLineasRepetidasYListasVacias()
    {
        var repetidas = new CrearFacturaRequest(1, new List<LineaFacturaRequest>
        {
            new(1, 2), new(1, 3)
        });
        var vacia = new CrearFacturaRequest(1, new List<LineaFacturaRequest>());
        var valida = new CrearFacturaRequest(1, new List<LineaFacturaRequest> { new(1, 2), new(2, 1) });

        var validador = new CrearFacturaRequestValidator();

        Assert.False(validador.Validate(repetidas).IsValid);
        Assert.False(validador.Validate(vacia).IsValid);
        Assert.True(validador.Validate(valida).IsValid);
    }
}
