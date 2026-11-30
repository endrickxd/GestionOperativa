using GestionOperativa.Domain.Entities;

namespace GestionOperativa.Application.Common.Interfaces;

public interface IJwtTokenService
{
    (string Token, DateTime ExpiraEn) Generar(Usuario usuario);
}