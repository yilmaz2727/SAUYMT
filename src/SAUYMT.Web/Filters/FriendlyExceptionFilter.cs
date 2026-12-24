using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;
using Microsoft.EntityFrameworkCore;
using SAUYMT.Application.Abstractions;
using SAUYMT.Domain.Common;
using SAUYMT.Web.Models;

namespace SAUYMT.Web.Filters;

public sealed class FriendlyExceptionFilter : IExceptionFilter
{
    public void OnException(ExceptionContext context)
    {
        if (context.Exception is AccessDeniedException) { context.Result = new ForbidResult(); context.ExceptionHandled = true; return; }
        var message = context.Exception switch
        {
            BusinessRuleException ex => ex.Message,
            ValidationException => "Alanları kontrol ederek tekrar deneyin.",
            DbUpdateConcurrencyException => "Kayıt değiştirildi. Sayfayı yenileyerek tekrar deneyin.",
            DbUpdateException => "İşlem kaydedilemedi. Aynı isim/numara ile kayıt veya ilişkili veriler olabilir.",
            _ => null
        };
        if (message is null) return;
        context.Result = new ViewResult { ViewName = "Failure", StatusCode = 409, ViewData = new Microsoft.AspNetCore.Mvc.ViewFeatures.ViewDataDictionary<FailureModel>(new Microsoft.AspNetCore.Mvc.ModelBinding.EmptyModelMetadataProvider(), context.ModelState) { Model = new(message) } };
        context.ExceptionHandled = true;
    }
}
