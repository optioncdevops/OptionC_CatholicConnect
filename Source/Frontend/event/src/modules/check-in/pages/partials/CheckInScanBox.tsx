import { useRef, useState, type FormEvent } from 'react'
import { ScanLine } from 'lucide-react'
import { notify } from '@app/components/feedback'
import { Form, TextField } from '@app/components/form'
import { Row } from '@app/components/layout'
import { Button, PrimaryCard, Icon } from '@app/components/ui'
import { useScanCheckIn } from '../../hooks/useCheckIn'
import { CHECK_IN_FIELD_LIMITS, validateAttendeeCode } from '../../validators/CheckIn.validator'

export interface CheckInScanBoxProps {
  /** The title of the page: the title of every toast (rule F-11). */
  pageTitle: string
  /** The event whose attendees are checked in. */
  eventId: number
}

/**
 * The scan box: a keyboard-wedge scanner types the code and presses Enter (the form submits), or the person types it and presses Check In. The
 * API's message is shown unchanged; on success the box is cleared and focused again for the next code.
 */
export function CheckInScanBox({ pageTitle, eventId }: CheckInScanBoxProps) {
  //#region Hooks
  const scan = useScanCheckIn()
  const inputRef = useRef<HTMLInputElement>(null)
  //#endregion

  //#region States
  const [code, setCode] = useState('')
  //#endregion

  //#region Handlers
  const submit = (event: FormEvent<HTMLFormElement>) => {
    event.preventDefault()
    const refused = validateAttendeeCode(code)
    if (refused) {
      notify.error(pageTitle, refused)
      inputRef.current?.focus()
      return
    }
    scan.mutate({ eventId, attendeeCode: code.trim() }, {
      onSuccess: (result) => {
        notify.result(pageTitle, result)
        setCode('')
        inputRef.current?.focus()
      },
      onError: (e) => {
        notify.failure(pageTitle, e)
        inputRef.current?.focus()
      },
    })
  }
  //#endregion

  //#region Render
  return (
    <PrimaryCard title="Scan Attendee">
      <Form id="formCheckInScan" onSubmit={submit}>
        <Row align="end" wrap>
          <TextField
            ref={inputRef}
            id="txtAttendeeCode"
            label="Scan Or Enter Attendee Code"
            placeholder="Enter attendee code"
            autoFocus
            autoComplete="off"
            maxLength={CHECK_IN_FIELD_LIMITS.attendeeCode}
            value={code}
            onChange={(e) => { setCode(e.target.value) }}
          />
          <Button id="btnCheckIn" type="submit" variant="primary" startIcon={<Icon as={ScanLine} />} loading={scan.isPending}>Check In</Button>
        </Row>
      </Form>
    </PrimaryCard>
  )
  //#endregion
}
