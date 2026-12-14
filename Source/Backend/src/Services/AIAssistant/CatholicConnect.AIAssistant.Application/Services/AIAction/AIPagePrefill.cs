namespace CatholicConnect.AIAssistant.Application.Services.AIAction
{
    /// <summary>
    /// Reads a table the user pasted into the chat ("PH-4745, PH All Saints Catholic Church, Cincinnati ..." copied from a sheet, tab separated, with a header row) and prepares the values for the add form of the page, so the
    /// portal can open the form already filled. Nothing is saved and no model is called: the chat only reads the columns by their header, and the person opens the form from the card, completes the fields marked as not
    /// filled and presses Save on the page. The page that saves keeps all of its own rules (the Diocese API validates, checks the rights and scopes the record to the diocese). Only the Diocese Add Parish form is prepared
    /// today: it creates the parish administrator's login, so a password must be typed on the page and is never read from the chat, and a column named password is ignored. Pure functions: no database, no clock.
    /// </summary>
    public static class AIPagePrefill
    {
        /// <summary>The route of the Diocese Add Parish page.</summary>
        public const string ParishAddRoute = "/add-parish";

        /// <summary>The most records one message prepares; a longer table is better imported on the page (a table of more records is not prepared).</summary>
        public const int MaxRecords = 10;

        /// <summary>The longest value kept for one field (a longer text is cut).</summary>
        public const int MaxValueLength = 250;

        /// <summary>The fewest columns a pasted table has to be read as a table.</summary>
        public const int MinColumns = 3;

        /// <summary>The label of the administrator password, which is always still to be typed on the page (English).</summary>
        public const string PasswordLabelEn = "Administrator Password";

        /// <summary>The label of the administrator password (Spanish).</summary>
        public const string PasswordLabelEs = "Contraseña Del Administrador";

        /// <summary>The words (comparable form) that ask to add a record; a message with other text and none of these words is not a request to add.</summary>
        public static readonly IReadOnlySet<string> AddWords = new HashSet<string>(StringComparer.Ordinal)
        {
            "add", "create", "register", "enter", "insert", "new", "save", "import", "upload", "fill", "load", "make",
            "agregar", "agrega", "agregue", "anadir", "anade", "crear", "crea", "cree", "registrar", "registra", "ingresar", "ingresa", "insertar", "nueva", "nuevo", "nuevas", "nuevos", "guardar", "guarda", "cargar", "carga"
        };

        /// <summary>The cell texts (comparable form) that mean "nothing here yet" in a sheet; such a cell is left empty.</summary>
        public static readonly IReadOnlySet<string> PlaceholderTexts = new HashSet<string>(StringComparer.Ordinal)
        {
            string.Empty, "to be updated", "tbu", "tbd", "to be determined", "n a", "na", "none", "null", "unknown", "pending", "por actualizar", "pendiente", "ninguno"
        };

        /// <summary>The columns of the Diocese Add Parish form that a pasted table can fill, in the order of the form.</summary>
        public static readonly IReadOnlyList<AIPrefillField> ParishFields =
        [
            new() { Key = "code", LabelEn = "Id", LabelEs = "Id", Headers = ["id", "code", "parish id", "parish code", "codigo", "id de la parroquia", "codigo de la parroquia"] },
            new() { Key = "name", LabelEn = "Name", LabelEs = "Nombre", Required = true, Headers = ["name", "parish name", "parish", "nombre", "parroquia", "nombre de la parroquia"] },
            new() { Key = "patron", LabelEn = "Patron", LabelEs = "Patrono", Required = true, Headers = ["patron", "patron saint", "patrono", "santo patron"] },
            new() { Key = "vicariateName", LabelEn = "Deanery", LabelEs = "Decanato", Headers = ["deanery name", "deanery", "vicariate", "vicariate name", "decanato", "vicariato", "nombre del decanato"] },
            new() { Key = "establishedOn", LabelEn = "Establishment Date", LabelEs = "Fecha De Establecimiento", Required = true, IsDate = true, Headers = ["establishment date", "established", "established on", "date established", "fecha de establecimiento", "fecha de fundacion"] },
            new() { Key = "startedOn", LabelEn = "Start Date", LabelEs = "Fecha De Inicio", IsDate = true, Headers = ["start date", "started on", "fecha de inicio"] },
            new() { Key = "pastorName", LabelEn = "Parish Priest", LabelEs = "Párroco", Headers = ["parish priest", "pastor", "priest", "parroco", "sacerdote"] },
            new() { Key = "addressLine1", LabelEn = "Address", LabelEs = "Dirección", Required = true, Headers = ["address", "address line 1", "street", "street address", "direccion"] },
            new() { Key = "addressLine2", LabelEn = "Address Line 2", LabelEs = "Dirección Línea 2", Headers = ["address line 2", "direccion 2"] },
            new() { Key = "city", LabelEn = "City", LabelEs = "Ciudad", Required = true, Headers = ["city", "ciudad"] },
            new() { Key = "stateName", LabelEn = "State", LabelEs = "Estado", Required = true, Headers = ["state", "estado"] },
            new() { Key = "zipCode", LabelEn = "Zip Code", LabelEs = "Código Postal", Required = true, Headers = ["zip code", "zip", "postal code", "zipcode", "codigo postal"] },
            new() { Key = "countryName", LabelEn = "Country", LabelEs = "País", Required = true, Headers = ["country", "pais"] },
            new() { Key = "mobile", LabelEn = "Mobile Number", LabelEs = "Teléfono Móvil", Required = true, IsPhone = true, Headers = ["mobile number", "mobile", "phone", "phone number", "cell", "cell phone", "telefono movil", "celular", "telefono"] },
            new() { Key = "landline", LabelEn = "Landline", LabelEs = "Teléfono Fijo", IsPhone = true, Headers = ["landline", "land line", "office phone", "telefono fijo"] },
            new() { Key = "email", LabelEn = "Email", LabelEs = "Correo Electrónico", Required = true, Headers = ["email", "e mail", "email address", "correo", "correo electronico"] },
            new() { Key = "website", LabelEn = "Website", LabelEs = "Sitio Web", Headers = ["website", "web site", "web", "sitio web"] },
            new() { Key = "adminFirstName", LabelEn = "Administrator First Name", LabelEs = "Nombre Del Administrador", Required = true, Headers = ["administrator first name", "admin first name", "nombre del administrador"] },
            new() { Key = "adminLastName", LabelEn = "Administrator Last Name", LabelEs = "Apellido Del Administrador", Required = true, Headers = ["administrator last name", "admin last name", "apellido del administrador"] },
            new() { Key = "adminEmail", LabelEn = "Administrator Email", LabelEs = "Correo Del Administrador", Required = true, Headers = ["administrator email", "admin email", "correo del administrador"] },
            new() { Key = "adminGender", LabelEn = "Administrator Gender", LabelEs = "Género Del Administrador", Required = true, Headers = ["administrator gender", "admin gender", "genero del administrador"] }
        ];

        /// <summary>
        /// Reads the pasted table of a message for the add page of the portal. The table is the first run of lines that holds tabs: its first line is the header row (at least <see cref="MinColumns"/> columns, one of them the
        /// name) and every following line with at least <see cref="MinColumns"/> columns is a record; the other lines of the message are the request. A message whose request holds words but none of
        /// <see cref="AddWords"/> is not a request to add and is left alone. A cell that is empty or a placeholder ("To Be Updated -") leaves the field empty; a date is read as month/day/year or year-month-day; a column
        /// that names a password is never read.
        /// </summary>
        /// <param name="portal">The portal from the token: only the Diocese portal has a form to prepare today.</param>
        /// <param name="message">The user's message, as typed (tabs kept).</param>
        /// <param name="language">The chat language: en or es (it chooses the labels of the empty fields).</param>
        /// <returns>The records and the page; null when the message holds no readable table, asks for something else, or holds more than <see cref="MaxRecords"/> records.</returns>
        public static AIPrefillRequest? Parse(string? portal, string? message, string language)
        {
            if (portal != AIChatLimits.DiocesePortal || string.IsNullOrWhiteSpace(message) || !message.Contains('\t'))
            {
                return null;
            }

            bool spanish = AIChatMessages.Spanish.Equals(language, StringComparison.OrdinalIgnoreCase);
            string[] lines = message.Replace("\r\n", "\n", StringComparison.Ordinal).Replace('\r', '\n').Split('\n');
            int headerIndex = -1;
            var columns = new List<AIPrefillField?>();
            for (int i = 0; i < lines.Length && headerIndex < 0; i++)
            {
                string[] cells = lines[i].Split('\t');
                if (cells.Length < MinColumns)
                {
                    continue;
                }

                var mapped = cells.Select(cell =>
                {
                    string header = ConversionHelper.ToMatchingText(cell);
                    return ParishFields.FirstOrDefault(field => field.Headers.Contains(header));
                }).ToList();
                if (mapped.Count(field => field is not null) >= MinColumns && mapped.Any(field => field?.Key == "name"))
                {
                    headerIndex = i;
                    columns = mapped;
                }
            }

            if (headerIndex < 0)
            {
                return null;
            }

            var records = new List<AIPrefillRecord>();
            var requestWords = new List<string>();
            for (int i = 0; i < lines.Length; i++)
            {
                if (i == headerIndex)
                {
                    continue;
                }

                string[] cells = lines[i].Split('\t');
                if (i < headerIndex || cells.Length < MinColumns)
                {
                    requestWords.AddRange(ConversionHelper.ToMatchingText(lines[i]).Split(' ', StringSplitOptions.RemoveEmptyEntries));
                    continue;
                }

                var values = new Dictionary<string, string>(StringComparer.Ordinal);
                for (int c = 0; c < columns.Count && c < cells.Length; c++)
                {
                    var field = columns[c];
                    string cell = cells[c].Trim().Trim('"').Trim();
                    if (field is null || PlaceholderTexts.Contains(ConversionHelper.ToMatchingText(cell)) || values.ContainsKey(field.Key))
                    {
                        continue;
                    }

                    string value = new([.. cell.Where(character => !char.IsControl(character))]);
                    if (field.IsDate)
                    {
                        if (!ConversionHelper.TryParseTypedDate(value, out var date))
                        {
                            continue;
                        }

                        value = date.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
                    }
                    else if (field.IsPhone && value.Count(char.IsDigit) == 10 && value.All(character => char.IsDigit(character) || " ()-.+".Contains(character, StringComparison.Ordinal)))
                    {
                        value = new string([.. value.Where(char.IsDigit)]);
                    }

                    value = ConversionHelper.LimitText(value, MaxValueLength) ?? string.Empty;
                    if (value.Length > 0)
                    {
                        values[field.Key] = value;
                    }
                }

                if (!values.TryGetValue("name", out string? name))
                {
                    continue;
                }

                var missing = ParishFields
                    .Where(field => field.Required && !values.ContainsKey(field.Key) && !(field.Key == "countryName" && values.ContainsKey("stateName")))
                    .Select(field => spanish ? field.LabelEs : field.LabelEn)
                    .Append(spanish ? PasswordLabelEs : PasswordLabelEn)
                    .ToList();
                records.Add(new AIPrefillRecord { Subject = name, Values = values, Missing = missing });
            }

            bool asksToAdd = requestWords.Count == 0 || requestWords.Any(AddWords.Contains);
            return records.Count == 0 || records.Count > MaxRecords || !asksToAdd ? null : new AIPrefillRequest { Route = ParishAddRoute, Records = records };
        }

        /// <summary>
        /// Builds the navigation card of a pasted table: one page of the card for each record, opening the add page and carrying the record's values and its empty required fields. The add page comes from the Published
        /// catalog with the menu path and the right of the role already judged by the navigation service; a role that may not add gets no card.
        /// </summary>
        /// <param name="addPageCard">The card the navigation service built for the add route (the add page included only when the role may add), or null.</param>
        /// <param name="request">The records read from the table.</param>
        /// <returns>The card; null when the add page is not on the given card.</returns>
        public static AINavigationCardResult? BuildCard(AINavigationCardResult? addPageCard, AIPrefillRequest request)
        {
            ArgumentNullException.ThrowIfNull(request);
            var page = addPageCard?.Pages.FirstOrDefault(item => string.Equals(item.Route, request.Route, StringComparison.Ordinal));
            if (page is null)
            {
                return null;
            }

            return new AINavigationCardResult
            {
                Pages = [.. request.Records.Select(record => new AINavigationPageResult
                {
                    Title = page.Title,
                    Path = [.. page.Path],
                    Route = page.Route,
                    Links = [],
                    Prefill = new AINavigationPrefillResult { Subject = record.Subject, Values = new Dictionary<string, string>(record.Values, StringComparer.Ordinal), Missing = [.. record.Missing] }
                })]
            };
        }
    }
}
