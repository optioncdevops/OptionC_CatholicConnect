/**
 * The header of a report column named by a legacy alias (`FullName`, `TimeOfDay`, `StartDate`): the alias split into words (`Full Name`,
 * `Time Of Day`, `Start Date`). A name that already has a space, and an acronym (`ID`, `SV`), is left as it is.
 */
export const toReportHeader = (name: string): string => {
  const text = name.trim()
  if (text.includes(' ')) return text
  const spaced = text.replace(/([a-z0-9])([A-Z])/g, '$1 $2').replace(/([A-Z]+)([A-Z][a-z])/g, '$1 $2').replace(/[_-]+/g, ' ')
  return spaced.charAt(0).toUpperCase() + spaced.slice(1)
}
