import type { FieldOption } from '@app/components/formControls'
import { intToText } from '@app/utilities/valueConvert'
import type { CertificateSacrament, CertificateTemplate, SacramentSection } from '../types/ReportSetting.types'

/** The four cards of the page, in the order of the sacramental register. */
export const SACRAMENT_SECTIONS: readonly SacramentSection[] = Object.freeze([
  { sacramentType: 1, title: 'Baptism Certificate', key: 'Baptism' },
  { sacramentType: 2, title: 'First Holy Communion Certificate', key: 'HolyCommunion' },
  { sacramentType: 3, title: 'Confirmation Certificate', key: 'Confirmation' },
  { sacramentType: 4, title: 'Holy Matrimony Certificate', key: 'Matrimony' },
])

/** The templates of one sacrament, in the API's order. */
export const templatesOf = (templates: readonly CertificateTemplate[], sacramentType: CertificateSacrament): CertificateTemplate[] =>
  templates.filter((template) => template.sacramentType === sacramentType)

/** The radio options of a card: the template name (the default one says so) and its description. */
export const toTemplateOptions = (templates: readonly CertificateTemplate[]): FieldOption[] =>
  templates.map((template) => ({
    value: intToText(template.id),
    label: template.isDefault ? `${template.name} (Default)` : template.name,
    description: template.description ?? undefined,
  }))

/** The id of the template the parish prints, as the radio value; empty when the API marked none. */
export const selectedTemplateId = (templates: readonly CertificateTemplate[]): string => {
  const selected = templates.find((template) => template.isSelected)
  return selected ? intToText(selected.id) : ''
}
