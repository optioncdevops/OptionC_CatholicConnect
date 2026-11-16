import { useState } from 'react'
import { Select } from '@app/components/form'
import { appConfig } from '@app/config/app.config'
import { useDebounce } from '@app/hooks/useDebounce'
import { useSurveyEventPicks } from '../hooks/useSurveys'
import { toSurveyEventOptions, toSurveyEventPickQuery } from '../utils/surveyUtils'

export interface SurveyEventSelectProps {
  /** Id of the select (`filterSurveyEvent`). */
  id: string
  label: string
  placeholder: string
  /** The id of the chosen event as text, or `null` when none is chosen. */
  value: string | null
  /** Called with the id of the chosen event as text, or `null` when the choice is cleared. */
  onChange: (value: string | null) => void
  clearable?: boolean
  disabled?: boolean
  error?: string
  required?: boolean
}

/**
 * An event select searched on the server (the start of the event name, debounced). It remembers the name of the chosen event, so the chosen
 * event keeps its name while the typed text changes the list.
 */
export function SurveyEventSelect({ id, label, placeholder, value, onChange, clearable = true, disabled, error, required }: SurveyEventSelectProps) {
  //#region States
  const [text, setText] = useState('')
  const [chosen, setChosen] = useState<{ value: string; label: string }>()
  //#endregion

  //#region Functions
  const search = useDebounce(text, appConfig.searchDebounceMs)
  const picks = useSurveyEventPicks(toSurveyEventPickQuery(search))
  const found = toSurveyEventOptions(picks.data)
  const options = chosen && !found.some((option) => option.value === chosen.value) ? [chosen, ...found] : found
  //#endregion

  //#region Handlers
  const pick = (next: string | null) => {
    setChosen(next === null ? undefined : options.find((option) => option.value === next))
    onChange(next)
  }
  //#endregion

  //#region Render
  return (
    <Select
      id={id}
      label={label}
      placeholder={placeholder}
      value={value}
      clearable={clearable}
      disabled={disabled}
      required={required}
      error={error}
      options={options}
      loading={picks.isFetching}
      onSearch={setText}
      onChange={pick}
    />
  )
  //#endregion
}
