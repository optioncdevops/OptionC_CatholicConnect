import { useWatch, type Control } from 'react-hook-form'
import { FormTextField } from '@app/components/formControls'
import type { StoreSettingFormValues } from '../../types/VirtualStore.types'
import { STORE_WEEKDAYS } from '../../utils/virtualStoreUtils'

export interface StoreHourTimeFieldProps {
  control: Control<StoreSettingFormValues>
  /** The weekday by its position in the form (0 Monday to 6 Sunday). */
  day: 0 | 1 | 2 | 3 | 4 | 5 | 6
  /** Which time of the day the cell holds. */
  kind: 'open' | 'close'
}

/** The Opens At or Closes At cell of a weekday in the opening hours table: a time field that is disabled while the weekday is not marked Open. */
export function StoreHourTimeField({ control, day, kind }: StoreHourTimeFieldProps) {
  //#region Hooks
  const isOpen = useWatch({ control, name: `hours.${day}.isOpen` })
  //#endregion

  //#region Render
  return kind === 'open'
    ? <FormTextField control={control} id={`dtpStoreDayOpenTime${String(day + 1)}`} name={`hours.${day}.openTime`} label={`${STORE_WEEKDAYS[day]} Opens At`} hideLabel type="time" placeholder="Select opening time" disabled={!isOpen} />
    : <FormTextField control={control} id={`dtpStoreDayCloseTime${String(day + 1)}`} name={`hours.${day}.closeTime`} label={`${STORE_WEEKDAYS[day]} Closes At`} hideLabel type="time" placeholder="Select closing time" disabled={!isOpen} />
  //#endregion
}
