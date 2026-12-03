using Desafio.Api.Dominio;
using Desafio.Api.Infraestrutura;
using Microsoft.EntityFrameworkCore;

namespace Desafio.Api.Aplicacao;

public class BeneficiarioServico(AppDbContext db)
{
    public async Task<Beneficiario> ObterAsync(Guid id, CancellationToken cancellationToken)
    {
        return await db.Beneficiarios
            .AsNoTracking()
            .FirstOrDefaultAsync(b => b.Id == id, cancellationToken)
            ?? throw new NaoEncontradoException("Beneficiário não encontrado");
    }

    public async Task<PaginaBeneficiarios> ListarAsync(
        int pagina,
        int tamanho,
        string? status,
        Guid? planoId,
        CancellationToken cancellationToken)
    {
        if (pagina < 1)
        {
            throw new ValidacaoException("Página inválida", [new DetalheErro("pagina", "minimo_1")]);
        }

        if (tamanho is < 1 or > 100)
        {
            throw new ValidacaoException("Tamanho inválido", [new DetalheErro("tamanho", "entre_1_e_100")]);
        }

        var consulta = db.Beneficiarios.AsNoTracking();

        if (status is not null)
        {
            var situacao = status switch
            {
                nameof(StatusBeneficiario.ATIVO) => StatusBeneficiario.ATIVO,
                nameof(StatusBeneficiario.INATIVO) => StatusBeneficiario.INATIVO,
                _ => throw new ValidacaoException("Situação inválida", [new DetalheErro("status", "invalido")])
            };

            consulta = consulta.Where(b => b.Status == situacao);
        }

        if (planoId is Guid id)
        {
            consulta = consulta.Where(b => b.PlanoId == id);
        }

        var total = await consulta.CountAsync(cancellationToken);
        var registrosIgnorados = ((long)pagina - 1) * tamanho;

        if (registrosIgnorados >= total)
        {
            return new PaginaBeneficiarios([], pagina, tamanho, total);
        }

        var dados = await consulta
            .OrderBy(b => b.DataCadastro)
            .ThenBy(b => b.Id)
            .Skip((int)registrosIgnorados)
            .Take(tamanho)
            .ToListAsync(cancellationToken);

        return new PaginaBeneficiarios(dados, pagina, tamanho, total);
    }
}

public sealed record PaginaBeneficiarios(
    IReadOnlyList<Beneficiario> Dados, int Pagina, int Tamanho, int Total);
