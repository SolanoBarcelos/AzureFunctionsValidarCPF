using System;
using System.IO;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Azure.WebJobs;
using Microsoft.Azure.WebJobs.Extensions.Http;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Logging;
using Newtonsoft.Json;
using System.Linq;
using System.Text.RegularExpressions;

namespace httpValidarCPF
{
    public static class fnvalidacpf
    {
        [FunctionName("fnvalidacpf")]
        public static async Task<IActionResult> Run(
            [HttpTrigger(AuthorizationLevel.Function, "post", Route = null)] HttpRequest req,
            ILogger log)
        {
            log.LogInformation("Iniciando a validação do CPF.");

            string requestBody = await new StreamReader(req.Body).ReadToEndAsync();
            dynamic data = JsonConvert.DeserializeObject(requestBody);
            if (data == null)
                return new BadRequestObjectResult("Informe um CPF");

            string cpf = data?.cpf;

            if (CPFValidator(cpf) == false)
                return new BadRequestObjectResult("CPF inválido");

            var responseMessage = "CPF válido";

            return new OkObjectResult(responseMessage);
        }

        public static bool CPFValidator(string cpf)
        {
            if (string.IsNullOrWhiteSpace(cpf))
                return false;

            cpf = cpf.Trim();

            // Passo 1 — REGEX de formato (com lookahead para barrar "000.000.000-00" e "00000000000")
            // Aceita: 000.000.000-00 OU 00000000000 (mas barra sequências iguais)
            var pattern = @"^(?!(\d)\1{10}$)(?!(\d)\1{2}\.\1{3}\.\1{3}-\1{2}$)(?:\d{3}\.\d{3}\.\d{3}-\d{2}|\d{11})$";
            if (!Regex.IsMatch(cpf, pattern))
                return false;

            // Normaliza: mantém só dígitos
            var digitos = Regex.Replace(cpf, @"\D", "");
            if (digitos.Length != 11)
                return false;

            // Passo 2 — Validação dos dígitos verificadores (DV1 e DV2)
            int SomaDV(string numeros, int[] pesos)
            {
                int soma = 0;
                for (int i = 0; i < pesos.Length; i++)
                    soma += (numeros[i] - '0') * pesos[i];
                return soma;
            }

            int[] mult1 = { 10, 9, 8, 7, 6, 5, 4, 3, 2 };
            int[] mult2 = { 11, 10, 9, 8, 7, 6, 5, 4, 3, 2 };

            int soma = SomaDV(digitos, mult1);
            int resto = soma % 11;
            int dv1 = resto < 2 ? 0 : 11 - resto;

            soma = SomaDV(digitos, mult2);
            resto = soma % 11;
            int dv2 = resto < 2 ? 0 : 11 - resto;

            return (digitos[9] - '0') == dv1 && (digitos[10] - '0') == dv2;
        }

    }
}
