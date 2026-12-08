import { ArrowRight } from '@app/components/icons/fontAwesome'
import { Fact, Grid } from '@app/components/layout'
import { Button, Icon, SecondaryCard } from '@app/components/ui'
import type { InstitutionOption } from '../../types/Authentication.types'
import { institutionSummary } from '../../utils/authenticationUtils'

interface InstitutionChoiceCardProps {
  option: InstitutionOption
  /** This institution is being opened: its button shows the loader. */
  opening: boolean
  /** Another institution is being opened: this button waits. */
  disabled: boolean
  onOpen: (option: InstitutionOption) => void
}

/** One institution on Choose Your Institution: its name, type and city, diocese and the person's role in it, and the button that opens it. */
export function InstitutionChoiceCard({ option, opening, disabled, onOpen }: InstitutionChoiceCardProps) {
  //#region Render
  return (
    <SecondaryCard
      id={`cardInstitution${String(option.institutionId)}`}
      title={option.institutionName}
      description={institutionSummary(option)}
      actions={
        <Button id={`btnOpenInstitution${String(option.institutionId)}`} variant="primary" size="sm" endIcon={<Icon as={ArrowRight} />} loading={opening} disabled={disabled} onClick={() => { onOpen(option) }}>
          Open
        </Button>
      }
    >
      <Grid cols={2}>
        <Fact id={`txtInstitutionDiocese${String(option.institutionId)}`} label="Diocese" value={option.dioceseName} />
        <Fact id={`txtInstitutionRole${String(option.institutionId)}`} label="Your Role" value={option.roleName} />
      </Grid>
    </SecondaryCard>
  )
  //#endregion
}
