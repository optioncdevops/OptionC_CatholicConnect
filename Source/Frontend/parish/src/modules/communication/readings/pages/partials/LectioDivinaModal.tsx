import { Play, RotateCcw } from '@app/components/icons/fontAwesome'
import { Row, Stack, Text } from '@app/components/layout'
import { Button, Icon, Modal, TertiaryCard } from '@app/components/ui'
import { intToText } from '@app/utilities/valueConvert'
import { useCountdown } from '../../hooks/useReadings'
import { LECTIO_STEPS, LECTIO_TIMER_SECONDS, formatCountdown } from '../../utils/readingUtils'

interface LectioDivinaModalProps {
  reference: string
  onClose: () => void
}

/** The Lectio Divina dialog: the four steps and a five-minute timer that runs in the browser (it can be stopped and reset). */
export function LectioDivinaModal({ reference, onClose }: LectioDivinaModalProps) {
  //#region Hooks
  const timer = useCountdown(LECTIO_TIMER_SECONDS)
  //#endregion

  //#region Handlers
  const close = () => {
    timer.reset()
    onClose()
  }
  //#endregion

  //#region Render
  const finished = !timer.running && timer.remaining === 0
  return (
    <Modal
      id="dlgLectioDivina"
      open
      onClose={close}
      title={reference === '' ? 'Lectio Divina' : `Lectio Divina \u00b7 ${reference}`}
      size="md"
      footer={<Button id="btnLectioDone" variant="primary" onClick={close}>Done</Button>}
    >
      <Stack gap={3}>
        {LECTIO_STEPS.map((step) => (
          <TertiaryCard key={step.number} id={`cardLectioStep${intToText(step.number)}`}>
            <Stack gap={1}>
              <Text weight="semibold">{`${intToText(step.number)}. ${step.title}`}</Text>
              <Text tone="muted">{step.text}</Text>
            </Stack>
          </TertiaryCard>
        ))}
        <Row gap={3} justify="center" wrap>
          <Text id="txtLectioTimer" size="2xl" weight="semibold">{formatCountdown(timer.remaining)}</Text>
          {timer.running ? (
            <Button id="btnLectioStopTimer" variant="outline" startIcon={<Icon as={RotateCcw} />} onClick={timer.reset}>Stop Timer</Button>
          ) : (
            <Button id="btnLectioStartTimer" variant="primary" startIcon={<Icon as={Play} />} onClick={timer.start}>{finished ? 'Restart 5-Minute Timer' : 'Start 5-Minute Timer'}</Button>
          )}
        </Row>
      </Stack>
    </Modal>
  )
  //#endregion
}
