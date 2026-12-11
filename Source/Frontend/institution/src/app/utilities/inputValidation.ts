import { applyInputFormat } from '@app/utilities/inputFormat'

/**
 * How a text field restricts what is typed or pasted: `lettersOnly` keeps letters and spaces, `digitsOnly` digits, `decimalOnly` a number with a decimal point,
 * `alphanumeric` letters, digits and spaces, and `phone` and `zip` shape a US phone number and zip code.
 */
export type InputValidationRule = 'lettersOnly' | 'digitsOnly' | 'decimalOnly' | 'alphanumeric' | 'phone' | 'zip'

export interface SanitizeInputOptions {
  /** The longest text kept. */
  maxLength?: number
  /** Digits kept after the decimal point (`decimalOnly`); 2 when not given. */
  decimalPlaces?: number
}

/** Keeps only what a rule allows of a typed or pasted text, then cuts it to `maxLength`. */
export function sanitizeInputValue(raw: string, rule: InputValidationRule, options: SanitizeInputOptions = {}): string {
  let text: string
  switch (rule) {
    case 'lettersOnly':
      text = raw.replace(/[^A-Za-z\s]/g, '')
      break
    case 'digitsOnly':
      text = raw.replace(/\D/g, '')
      break
    case 'alphanumeric':
      text = raw.replace(/[^A-Za-z0-9\s]/g, '')
      break
    case 'decimalOnly': {
      const [whole = '', ...rest] = raw.replace(/[^\d.]/g, '').split('.')
      text = rest.length > 0 ? `${whole}.${rest.join('').slice(0, options.decimalPlaces ?? 2)}` : whole
      break
    }
    case 'phone':
      return applyInputFormat('phone', raw)
    case 'zip':
      return applyInputFormat('zip', raw)
  }
  return options.maxLength === undefined ? text : text.slice(0, options.maxLength)
}
