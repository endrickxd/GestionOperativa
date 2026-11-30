namespace GestionOperativa.Application.Features.Facturas;

public interface IFacturaPdfGenerator
{
    byte[] Generar(FacturaDto factura);
}