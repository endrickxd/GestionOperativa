using System.Globalization;
using GestionOperativa.Application.Features.Facturas;
using Microsoft.Extensions.Configuration;
using QuestPDF.Fluent;
using QuestPDF.Helpers;
using QuestPDF.Infrastructure;

namespace GestionOperativa.Infrastructure.Services;

public class FacturaPdfGenerator : IFacturaPdfGenerator
{
    private static readonly CultureInfo Cultura = CultureInfo.InvariantCulture;

    private readonly string _empresa;
    private readonly string _identificacion;
    private readonly string _direccion;
    private readonly string _telefono;

    public FacturaPdfGenerator(IConfiguration config)
    {
        QuestPDF.Settings.License = LicenseType.Community;

        _empresa = config["Empresa:Nombre"] ?? "Mi Empresa";
        _identificacion = config["Empresa:Identificacion"] ?? "";
        _direccion = config["Empresa:Direccion"] ?? "";
        _telefono = config["Empresa:Telefono"] ?? "";
    }

    public byte[] Generar(FacturaDto f)
    {
        var fecha = f.Fecha.ToLocalTime();

        return Document.Create(documento =>
        {
            documento.Page(page =>
            {
                page.Size(PageSizes.A4);
                page.Margin(40);
                page.DefaultTextStyle(t => t.FontSize(10));

                // ----- Encabezado -----
                page.Header().Row(row =>
                {
                    row.RelativeItem().Column(col =>
                    {
                        col.Item().Text(_empresa).Bold().FontSize(16);
                        col.Item().Text($"Identificación: {_identificacion}");
                        col.Item().Text(_direccion);
                        col.Item().Text($"Tel: {_telefono}");
                    });

                    row.ConstantItem(190).Column(col =>
                    {
                        col.Item().AlignRight().Text("FACTURA").Bold().FontSize(18);
                        col.Item().AlignRight().Text(f.Numero).Bold();
                        col.Item().AlignRight().Text($"Fecha: {fecha:dd/MM/yyyy HH:mm}");

                        if (f.Anulada)
                        {
                            col.Item().AlignRight().Text("ANULADA")
                                .Bold().FontSize(14).FontColor(Colors.Red.Medium);

                            if (!string.IsNullOrWhiteSpace(f.MotivoAnulacion))
                                col.Item().AlignRight().Text($"Motivo: {f.MotivoAnulacion}").FontSize(9);
                        }
                    });
                });

                // ----- Contenido -----
                page.Content().PaddingVertical(15).Column(col =>
                {
                    col.Item().Background(Colors.Grey.Lighten4).Padding(8).Column(c =>
                    {
                        c.Item().Text("Cliente").Bold();
                        c.Item().Text(f.ClienteNombre);
                        c.Item().Text($"Identificación: {f.ClienteIdentificacion}");
                        c.Item().Text($"Atendido por: {f.Vendedor}");
                    });

                    col.Item().PaddingTop(15).Table(tabla =>
                    {
                        tabla.ColumnsDefinition(c =>
                        {
                            c.RelativeColumn(4);
                            c.RelativeColumn(1);
                            c.RelativeColumn(1.5f);
                            c.RelativeColumn(1.5f);
                        });

                        tabla.Header(h =>
                        {
                            h.Cell().Element(Cabecera).Text("Producto");
                            h.Cell().Element(Cabecera).AlignRight().Text("Cant.");
                            h.Cell().Element(Cabecera).AlignRight().Text("P. unit.");
                            h.Cell().Element(Cabecera).AlignRight().Text("Subtotal");
                        });

                        foreach (var d in f.Detalles)
                        {
                            tabla.Cell().Element(Celda).Text(d.NombreProducto);
                            tabla.Cell().Element(Celda).AlignRight().Text(d.Cantidad.ToString(Cultura));
                            tabla.Cell().Element(Celda).AlignRight().Text(Dinero(d.PrecioUnitario));
                            tabla.Cell().Element(Celda).AlignRight().Text(Dinero(d.Subtotal));
                        }
                    });

                    col.Item().AlignRight().PaddingTop(12).Width(220).Column(totales =>
                    {
                        Fila(totales, "Subtotal", f.Subtotal);
                        Fila(totales, $"IVA ({f.PorcentajeIva.ToString("0.##", Cultura)}%)", f.Iva);
                        Fila(totales, "TOTAL", f.Total, destacar: true);
                    });
                });

                // ----- Pie -----
                page.Footer().AlignCenter().Text(t =>
                {
                    t.Span("Página ");
                    t.CurrentPageNumber();
                    t.Span(" de ");
                    t.TotalPages();
                });
            });
        }).GeneratePdf();
    }

    private static IContainer Cabecera(IContainer c) =>
        c.Background(Colors.Grey.Lighten2).Padding(5).DefaultTextStyle(x => x.Bold());

    private static IContainer Celda(IContainer c) =>
        c.BorderBottom(1).BorderColor(Colors.Grey.Lighten2).Padding(5);

    private static void Fila(ColumnDescriptor col, string etiqueta, decimal valor, bool destacar = false)
    {
        col.Item()
            .DefaultTextStyle(x => destacar ? x.Bold().FontSize(12) : x)
            .Row(r =>
            {
                r.RelativeItem().Text(etiqueta);
                r.ConstantItem(90).AlignRight().Text(Dinero(valor));
            });
    }

    private static string Dinero(decimal valor) => $"$ {valor.ToString("N2", Cultura)}";
}
