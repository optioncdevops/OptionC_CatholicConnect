import type { Control } from 'react-hook-form'
import { FormGrid, FormSection, FormTextField } from '@app/components/formControls'
import { Stack } from '@app/components/layout'
import { todayIsoDate } from '@app/utilities/dateFormat'
import { toPascalCase } from '@app/utilities/valueConvert'
import type { ReligiousPersonFormValues, ReligiousSacrament } from '../../types/ReligiousPerson.types'
import { sacramentMaxLength } from '../../validators/ReligiousPerson.validator'

/** One field of a sacrament block: the form name, the Title Case label, the placeholder and whether it is a date. */
interface SacramentField {
  name: keyof ReligiousSacrament
  label: string
  /** The placeholder: `Select` for a date, `Enter` for a text, with the label in sentence case. */
  placeholder: string
  date?: boolean
}

/** The legacy Sacraments tab: Baptism, Holy Eucharist (with the date of reconciliation), Confirmation, Holy Orders and Anointing Of The Sick / Last Rites. */
const BLOCKS: readonly { key: string; title: string; fields: readonly SacramentField[] }[] = [
  { key: 'baptism', title: 'Baptism', fields: [
    { name: 'baptismDate', label: 'Date Of Baptism', placeholder: 'Select date of baptism', date: true }, { name: 'baptismGodfather', label: 'Name Of The Godfather', placeholder: 'Enter name of the godfather' }, { name: 'baptismGodmother', label: 'Name Of The Godmother', placeholder: 'Enter name of the godmother' },
    { name: 'baptismParish', label: 'Name Of The Parish', placeholder: 'Enter name of the parish' }, { name: 'baptismPastor', label: 'Name Of The Pastor', placeholder: 'Enter name of the pastor' }, { name: 'baptismPlace', label: 'Name Of The Place', placeholder: 'Enter name of the place' },
  ] },
  { key: 'eucharist', title: 'Holy Eucharist', fields: [
    { name: 'eucharistDate', label: 'Date Of First Holy Communion', placeholder: 'Select date of first holy communion', date: true }, { name: 'reconciliationDate', label: 'Date Of Reconciliation', placeholder: 'Select date of reconciliation', date: true },
    { name: 'eucharistParish', label: 'Name Of The Parish', placeholder: 'Enter name of the parish' }, { name: 'eucharistPastor', label: 'Name Of The Pastor', placeholder: 'Enter name of the pastor' }, { name: 'eucharistPlace', label: 'Name Of The Place', placeholder: 'Enter name of the place' },
  ] },
  { key: 'confirmation', title: 'Confirmation', fields: [
    { name: 'confirmationDate', label: 'Date Of Confirmation', placeholder: 'Select date of confirmation', date: true }, { name: 'confirmationParish', label: 'Name Of The Parish', placeholder: 'Enter name of the parish' },
    { name: 'confirmationPastor', label: 'Name Of The Pastor', placeholder: 'Enter name of the pastor' }, { name: 'confirmationPlace', label: 'Name Of The Place', placeholder: 'Enter name of the place' },
  ] },
  { key: 'ordination', title: 'Holy Orders', fields: [
    { name: 'ordinationDate', label: 'Date Of Ordination', placeholder: 'Select date of ordination', date: true }, { name: 'ordinationParish', label: 'Name Of The Parish', placeholder: 'Enter name of the parish' }, { name: 'ordinationBishop', label: 'Name Of The Bishop', placeholder: 'Enter name of the bishop' },
    { name: 'ordinationPlace', label: 'Name Of The Place', placeholder: 'Enter name of the place' }, { name: 'ordinationWitness1', label: 'First Witness', placeholder: 'Enter first witness' }, { name: 'ordinationWitness2', label: 'Second Witness', placeholder: 'Enter second witness' },
  ] },
  { key: 'anointing', title: 'Anointing Of The Sick / Last Rites', fields: [
    { name: 'anointingDate', label: 'Date', placeholder: 'Select date', date: true }, { name: 'anointingPlace', label: 'Name Of The Place', placeholder: 'Enter name of the place' }, { name: 'anointingParish', label: 'Name Of The Parish', placeholder: 'Enter name of the parish' },
    { name: 'anointingPastor', label: 'Name Of The Pastor', placeholder: 'Enter name of the pastor' }, { name: 'burialPlace', label: 'Place Of Burial', placeholder: 'Enter place of burial' }, { name: 'burialRites', label: 'Buried With The Rites Of', placeholder: 'Enter buried with the rites of' },
  ] },
]

export interface SacramentFieldsProps {
  control: Control<ReligiousPersonFormValues>
}

/** The sacrament blocks of the person form; every value is optional, a date is not in the future and a text fits its column. */
export function SacramentFields({ control }: SacramentFieldsProps) {
  //#region Render
  const today = todayIsoDate()

  return (
    <Stack gap={4}>
      {BLOCKS.map((block) => (
        <FormSection level="secondary" key={block.key} id={`section${toPascalCase(block.key)}`} title={block.title}>
          <FormGrid cols={block.fields.length === 4 ? 4 : 3}>
            {block.fields.map((field) => (
              field.date
                ? <FormTextField key={field.name} control={control} id={`dtp${toPascalCase(field.name)}`} name={field.name} label={field.label} type="date" placeholder={field.placeholder} max={today} />
                : <FormTextField key={field.name} control={control} id={`txt${toPascalCase(field.name)}`} name={field.name} label={field.label} placeholder={field.placeholder} maxLength={sacramentMaxLength(field.name)} />
            ))}
          </FormGrid>
        </FormSection>
      ))}
    </Stack>
  )
  //#endregion
}
