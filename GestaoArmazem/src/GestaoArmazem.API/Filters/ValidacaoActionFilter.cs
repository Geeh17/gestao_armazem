using FluentValidation;
using Microsoft.AspNetCore.Mvc.Filters;

namespace GestaoArmazem.API.Filters;

/// <summary>
/// Executa o IValidator&lt;T&gt; correspondente a cada argumento da action (DTOs vindos do body)
/// ANTES do controller. Se houver erros, lança ValidationException — o
/// ExceptionHandlingMiddleware traduz para HTTP 400 com as mensagens.
///
/// Sem este filtro, os validators de GestaoArmazem.Application.Validators ficam registrados
/// no DI (AddValidatorsFromAssemblyContaining) mas nunca são chamados por ninguém.
/// </summary>
public class ValidacaoActionFilter : IAsyncActionFilter
{
    private readonly IServiceProvider _services;

    public ValidacaoActionFilter(IServiceProvider services)
    {
        _services = services;
    }

    public async Task OnActionExecutionAsync(ActionExecutingContext context, ActionExecutionDelegate next)
    {
        foreach (var argumento in context.ActionArguments.Values)
        {
            if (argumento is null) continue;

            var tipoDoValidator = typeof(IValidator<>).MakeGenericType(argumento.GetType());
            if (_services.GetService(tipoDoValidator) is not IValidator validator) continue;

            var resultado = await validator.ValidateAsync(new ValidationContext<object>(argumento));
            if (!resultado.IsValid)
            {
                throw new ValidationException(resultado.Errors);
            }
        }

        await next();
    }
}
