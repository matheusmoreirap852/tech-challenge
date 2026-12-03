using Desafio.Api.Api.Contratos;
using Desafio.Api.Aplicacao;
using Desafio.Api.Dominio;
using Desafio.Api.Infraestrutura;
using Microsoft.AspNetCore.Mvc;

namespace Desafio.Api.Controllers;

[ApiController]
[Route("beneficiarios")]
[Produces("application/json")]
public class BeneficiariosController : ControllerBase
{
    private readonly AppDbContext _db;
    private readonly BeneficiarioServico _servico;

    public BeneficiariosController(AppDbContext db, BeneficiarioServico servico)
    {
        _db = db;
        _servico = servico;
    }

    [HttpGet("{id:guid}")]
    [ProducesResponseType<BeneficiarioResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType<ErroResponse>(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Obter(Guid id, CancellationToken cancellationToken)
    {
        var beneficiario = await _servico.ObterAsync(id, cancellationToken);
        return Ok(BeneficiarioResponse.De(beneficiario));
    }


    [HttpPost]
    public async Task<IActionResult> Criar([FromBody] Beneficiario beneficiario)
    {
        if (beneficiario.Cpf.Length == 11)
        {
            // Mesmo modelo do PlanoServico: a garantia de unicidade é o índice único da
            // tabela, e esta consulta prévia existe só para recusar o pedido antes de ele
            // chegar no banco.
            var existe = _db.Beneficiarios.Any(b => b.Cpf == beneficiario.Cpf);

            if (!existe)
            {
                _db.Beneficiarios.Add(beneficiario);
                await _db.SaveChangesAsync();

                return Ok(beneficiario);
            }

            return BadRequest("CPF ja cadastrado");
        }

        return BadRequest("CPF invalido");
    }

    [HttpGet]
    [ProducesResponseType<BeneficiariosPaginaResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType<ErroResponse>(StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> Listar(
        CancellationToken cancellationToken,
        [FromQuery] int pagina = 1,
        [FromQuery] int tamanho = 10,
        [FromQuery] string? status = null,
        [FromQuery(Name = "plano_id")] Guid? planoId = null)
    {
        var resultado = await _servico.ListarAsync(pagina, tamanho, status, planoId, cancellationToken);

        return Ok(new BeneficiariosPaginaResponse(
            resultado.Dados.Select(BeneficiarioResponse.De).ToList(),
            resultado.Pagina,
            resultado.Tamanho,
            resultado.Total));
    }

    // Listagem original para estudo.
    // O comentário original assume que todos os planos estão no contexto.
    // FindAsync consulta o banco quando a chave ainda não está rastreada.
    /*
    [HttpGet]
    public async Task<IActionResult> Listar()
    {
        var lista = await _db.Beneficiarios.ToListAsync();

        // O plano é resolvido aqui, e não na consulta principal, porque o FindAsync usa o
        // cache do contexto: a listagem continua fazendo uma única ida ao banco, qualquer
        // que seja o tamanho da página.
        foreach (var b in lista)
        {
            b.Plano = await _db.Planos.FindAsync(b.PlanoId);
        }

        return Ok(lista);
    }
    */
}
