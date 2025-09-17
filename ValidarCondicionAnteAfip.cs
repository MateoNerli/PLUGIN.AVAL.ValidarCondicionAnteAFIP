using Microsoft.Xrm.Sdk;
using Microsoft.Xrm.Sdk.Query;
using System;

namespace PLUGIN.AVAL.ValidarCondicionAnteAFIP
{
    public class ValidarCondicionAnteAfip : IPlugin
    {
        ITracingService tracingService;
        IOrganizationService service;

        public void Execute(IServiceProvider serviceProvider)
        {
            try
            {
                IPluginExecutionContext context = (IPluginExecutionContext)serviceProvider.GetService(typeof(IPluginExecutionContext));
                tracingService = (ITracingService)serviceProvider.GetService(typeof(ITracingService));
                IOrganizationServiceFactory serviceFactory = (IOrganizationServiceFactory)serviceProvider.GetService(typeof(IOrganizationServiceFactory));
                service = serviceFactory.CreateOrganizationService(context.UserId);

                if (context.InputParameters.Contains("Target") && context.InputParameters["Target"] is Entity entity)
                {
                    // Validación CASFOG
                    bool creadaPorCasfog = false;
                    if (entity.Attributes.Contains("new_creadaporapicasfog"))
                    {
                        creadaPorCasfog = entity.GetAttributeValue<bool>("new_creadaporapicasfog");
                    }
                    else if (context.MessageName != "Create") // Si es actualización y no viene el campo, hacer retrieve
                    {
                        var existing = service.Retrieve(
                            entity.LogicalName,
                            entity.Id,
                            new ColumnSet("new_creadaporapicasfog")
                        );

                        creadaPorCasfog = existing.GetAttributeValue<bool>("new_creadaporapicasfog");
                    }
                    // Si la cuenta fue creada por CASFOG, omitir validación
                    if (creadaPorCasfog)
                    {
                        tracingService.Trace("Cuenta creada por CASFOG. Se omite la validación.");
                        return;
                    }

                    // Valores por defecto
                    OptionSetValue estado = null;
                    EntityReference condicionAFIP = null;
                    OptionSetValue rol = null;

                    // Recuperar valores del Target
                    if (entity.Attributes.Contains("new_estadodelsocio"))
                        estado = entity.GetAttributeValue<OptionSetValue>("new_estadodelsocio");

                    if (entity.Attributes.Contains("new_rol"))
                        rol = entity.GetAttributeValue<OptionSetValue>("new_rol");

                    if (entity.Attributes.Contains("new_condiciondeinscripcionanteafip"))
                        condicionAFIP = entity.GetAttributeValue<EntityReference>("new_condiciondeinscripcionanteafip");

                    // Si falta alguno, hacer Retrieve al registro actual
                    if (estado == null || condicionAFIP == null || rol == null)
                    {
                        if (context.MessageName != "Create")
                        {
                            var existing = service.Retrieve(
                            entity.LogicalName,
                            entity.Id,
                            new ColumnSet("new_estadodelsocio", "new_condiciondeinscripcionanteafip", "new_rol")
                        );

                            if (estado == null)
                                estado = existing.GetAttributeValue<OptionSetValue>("new_estadodelsocio");

                            if (condicionAFIP == null)
                                condicionAFIP = existing.GetAttributeValue<EntityReference>("new_condiciondeinscripcionanteafip");

                            if (rol == null)
                                rol = existing.GetAttributeValue<OptionSetValue>("new_rol");
                        }
                    }

                    const int EstadoInicialCode = 100000002; // "Inicial"
                    const int RolAportanteCode = 100000000; // "Aportante"

                    bool estadoEsInicial = (estado != null && estado.Value == EstadoInicialCode);
                    bool rolEsAportante = (rol != null && rol.Value == RolAportanteCode);

                    //requerido solo si NO es Inicial y NO es Aportante
                    if (!estadoEsInicial && !rolEsAportante)
                    {
                        if (condicionAFIP == null)
                        {
                            throw new InvalidPluginExecutionException("El campo 'Condición de Inscripción ante AFIP' es obligatorio salvo en estado Inicial.");
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                throw new InvalidPluginExecutionException(ex.Message);
            }
        }
    }
}
