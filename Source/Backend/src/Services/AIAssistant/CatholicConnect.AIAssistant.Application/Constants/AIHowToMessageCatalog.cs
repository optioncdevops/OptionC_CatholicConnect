namespace CatholicConnect.AIAssistant.Application.Constants
{
    /// <summary>
    /// The texts of the how-to answer of the portal chat, by meaning. The wording is in <see cref="AIHowToTexts"/>, one English and one Spanish text per meaning (the Spanish is a first draft for a native speaker to review).
    /// </summary>
    public enum AIHowToText
    {
        /// <summary>The steps to add a record; {title}, {path}, {button} and {fields} are filled in.</summary>
        AddSteps = 1,

        /// <summary>The line that lists the required fields; {fields} is filled in.</summary>
        RequiredFields = 2,

        /// <summary>The line used when the form has no required field.</summary>
        NoRequiredFields = 3,

        /// <summary>The steps to change a record; {title} and {path} are filled in.</summary>
        EditSteps = 4,

        /// <summary>The sentence that offers to fill the form in the chat.</summary>
        FormOffer = 5,

        /// <summary>The question that goes with the choice of filling the form in the chat.</summary>
        FormQuestion = 6,

        /// <summary>The note under the choice of filling the form in the chat.</summary>
        FormHint = 7,

        /// <summary>The start of the label of the choice that opens the form in the chat.</summary>
        FillHere = 8,

        /// <summary>The name of the menu the path starts with.</summary>
        MainMenu = 9,

        /// <summary>The word of an add request in the text a choice sends (it opens the in-chat form).</summary>
        AddWord = 10
    }

    /// <summary>
    /// The English and Spanish wording of <see cref="AIHowToText"/>, and its lookup. Sentence case; the names of buttons and menus are bold (**) and keep Title Case.
    /// </summary>
    public static class AIHowToTexts
    {
        /// <summary>The separator of the menu path.</summary>
        public const string PathSeparator = " > ";

        /// <summary>
        /// Returns the text of one meaning in the language of the chat.
        /// </summary>
        /// <param name="text">The meaning.</param>
        /// <param name="language">The language: en or es (anything else is English).</param>
        /// <returns>The text.</returns>
        public static string Get(AIHowToText text, string language)
        {
            bool spanish = AIChatMessages.Spanish.Equals(language, StringComparison.OrdinalIgnoreCase);
            return text switch
            {
                AIHowToText.AddSteps => spanish
                    ? "Estos son los pasos para **{title}**:\n1. Abra **{path}**.\n2. Haga clic en **{button}**.\n3. {fields}\n4. Haga clic en **Guardar**."
                    : "Here are the steps for **{title}**:\n1. Open **{path}**.\n2. Click **{button}**.\n3. {fields}\n4. Click **Save**.",
                AIHowToText.RequiredFields => spanish ? "Complete los campos obligatorios: {fields}. Los demás campos son opcionales." : "Fill in the required fields: {fields}. The other fields are optional.",
                AIHowToText.NoRequiredFields => spanish ? "Complete los campos que necesite. Todos los campos son opcionales." : "Fill in the fields you need. All the fields are optional.",
                AIHowToText.EditSteps => spanish
                    ? "Estos son los pasos para **{title}**:\n1. Abra **{path}**.\n2. Busque el registro en la lista.\n3. Abra el menú de la fila del registro y elija **Editar**.\n4. Cambie los valores que necesite.\n5. Haga clic en **Guardar**."
                    : "Here are the steps for **{title}**:\n1. Open **{path}**.\n2. Find the record in the list.\n3. Open the row menu of the record and choose **Edit**.\n4. Change the values you need.\n5. Click **Save**.",
                AIHowToText.FormOffer => spanish ? "También puedo llenar el formulario aquí: elija **Llenar El Formulario Aquí**." : "I can also fill the form here: choose **Fill The Form Here**.",
                AIHowToText.FormQuestion => spanish ? "¿Quiere llenar el formulario aquí en el chat?" : "Do you want to fill the form here in the chat?",
                AIHowToText.FormHint => spanish ? "Abre el formulario en el chat. No se guarda nada hasta que usted apruebe." : "Opens the form in the chat. Nothing is saved until you approve it.",
                AIHowToText.FillHere => spanish ? "Llenar El Formulario Aquí" : "Fill The Form Here",
                AIHowToText.MainMenu => spanish ? "Menú Principal" : "Main Menu",
                AIHowToText.AddWord => spanish ? "agregar" : "add",
                _ => spanish ? "Menú Principal" : "Main Menu"
            };
        }
    }
}
