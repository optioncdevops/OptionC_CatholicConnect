import { z } from 'zod'
import { isoDatePart } from '@app/utilities/dateFormat'
import { digitsOnly } from '@app/utilities/inputFormat'
import type { CenterFormField } from '../types/DocumentCenter.types'

/** The field types of an online form (`DocumentFormLimits.Field*`). */
export const CENTER_FORM_FIELD_TYPE = Object.freeze({
  text: 1, longText: 2, number: 3, date: 4, email: 5, phone: 6, singleChoice: 7, multipleChoice: 8, yesNo: 9,
} as const)

/** The answer limits of `DocumentFormLimits` (and `ProfileLimits.PhoneMinDigits`); the API checks every answer again and is authoritative. */
export const CENTER_FORM_LIMITS = Object.freeze({
  /** A Text, Number, Date, Email, Phone, Single Choice or Yes/No answer. */
  textAnswer: 250,
  /** A Long Text answer (and a Multiple Choice answer as stored). */
  longAnswer: 4000,
  phoneMinDigits: 10,
} as const)

/** The two answers of a Yes/No field (`DocumentFormLimits.YesValue` / `NoValue`). */
export const CENTER_YES_NO = Object.freeze({ yes: 'Yes', no: 'No' } as const)

/**
 * The texts of the answer rules: the same as `ParishMessageCatalog.DocumentFormAnswer*`, each naming the field by its label (the label is the parish's own text).
 */
export const CENTER_FORM_MESSAGES = Object.freeze({
  required: (label: string) => `${label} Is Required.`,
  tooLong: (label: string, max: number) => `${label} Must Be ${String(max)} Characters Or Fewer.`,
  number: (label: string) => `${label} Must Be A Number.`,
  date: (label: string) => `${label} Must Be A Valid Date.`,
  email: (label: string) => `${label} Must Be A Valid Email Address.`,
  phone: (label: string) => `${label} Must Be A Valid Phone Number.`,
  choice: (label: string) => `${label} Must Be One Of The Listed Options.`,
  yesNo: (label: string) => `${label} Must Be Yes Or No.`,
})

/** A number as the API reads it (`ConversionHelper.TryToDecimalNumber`): an optional sign, digits and one decimal point, no thousands separator. */
const NUMBER_PATTERN = /^[+-]?(\d+\.?\d*|\.\d+)$/

/** An e-mail address (`DocumentFormLimits.EmailPattern`). */
const EMAIL_PATTERN = /^[A-Za-z0-9._%+'-]+@[A-Za-z0-9.-]+\.[A-Za-z]{2,}$/

/** The characters of a phone number (`ProfileLimits.PhonePattern`). */
const PHONE_PATTERN = /^[0-9+()\-.\s]+$/

/** The form value name of a field (`f{id}`): the key of its answer in `CenterFormValues`. */
export const centerFieldName = (fieldId: number): string => `f${String(fieldId)}`

/** The message of the first rule a text answer breaks, or undefined (an empty answer is checked by the caller). */
const textAnswerError = (field: CenterFormField, value: string): string | undefined => {
  const max = field.fieldType === CENTER_FORM_FIELD_TYPE.longText ? CENTER_FORM_LIMITS.longAnswer : CENTER_FORM_LIMITS.textAnswer
  if (value.length > max) return CENTER_FORM_MESSAGES.tooLong(field.label, max)
  switch (field.fieldType) {
    case CENTER_FORM_FIELD_TYPE.number: return NUMBER_PATTERN.test(value) ? undefined : CENTER_FORM_MESSAGES.number(field.label)
    case CENTER_FORM_FIELD_TYPE.date: return isoDatePart(value) === value ? undefined : CENTER_FORM_MESSAGES.date(field.label)
    case CENTER_FORM_FIELD_TYPE.email: return EMAIL_PATTERN.test(value) ? undefined : CENTER_FORM_MESSAGES.email(field.label)
    case CENTER_FORM_FIELD_TYPE.phone:
      return PHONE_PATTERN.test(value) && digitsOnly(value).length >= CENTER_FORM_LIMITS.phoneMinDigits ? undefined : CENTER_FORM_MESSAGES.phone(field.label)
    case CENTER_FORM_FIELD_TYPE.singleChoice: return field.options.includes(value) ? undefined : CENTER_FORM_MESSAGES.choice(field.label)
    case CENTER_FORM_FIELD_TYPE.yesNo: return value === CENTER_YES_NO.yes || value === CENTER_YES_NO.no ? undefined : CENTER_FORM_MESSAGES.yesNo(field.label)
    default: return undefined
  }
}

/**
 * The schema of the fill dialog, built from the form's fields (`DocumentCenterService.ValidateAnswers`): a required field needs an answer (only its "Is Required"
 * message while it is empty); a Text answer has at most 250 characters, a Long Text one 4000; a Number, Date (`yyyy-MM-dd`), Email or Phone (at least 10 digits)
 * answer must have that form; a choice answer must be one of the options; Yes/No is `Yes` or `No`. An empty optional field is not checked.
 */
export const centerFormSchema = (fields: readonly CenterFormField[]) =>
  z
    .object(Object.fromEntries(fields.map((field) => [
      centerFieldName(field.id),
      field.fieldType === CENTER_FORM_FIELD_TYPE.multipleChoice ? z.array(z.string()) : z.string(),
    ])) as Record<string, z.ZodString | z.ZodArray<z.ZodString>>)
    .superRefine((values, ctx) => {
      for (const field of fields) {
        const name = centerFieldName(field.id)
        const value = values[name]
        if (Array.isArray(value)) {
          if (value.length === 0 && field.isRequired) ctx.addIssue({ code: 'custom', path: [name], message: CENTER_FORM_MESSAGES.required(field.label) })
          else if (value.some((option) => !field.options.includes(option))) ctx.addIssue({ code: 'custom', path: [name], message: CENTER_FORM_MESSAGES.choice(field.label) })
          continue
        }
        const text = (value ?? '').trim()
        if (text === '') {
          if (field.isRequired) ctx.addIssue({ code: 'custom', path: [name], message: CENTER_FORM_MESSAGES.required(field.label) })
          continue
        }
        const message = textAnswerError(field, text)
        if (message) ctx.addIssue({ code: 'custom', path: [name], message })
      }
    })
