import { useNavigate } from 'react-router-dom'
import { ArrowRight, Home } from '@app/components/icons/fontAwesome'
import { DetailList, Row, Show } from '@app/components/layout'
import { Badge, Button, Icon, PrimaryCard } from '@app/components/ui'
import { formatDate } from '@app/utilities/dateFormat'
import type { MyHouseholdSummary } from '../../types/FamilyProfile.types'
import { familyCountLabel, familyProfileStatusTone, memberCountLabel, myHouseholdAddress, myHouseholdHead } from '../../utils/familyProfileUtils'

/** Props of the Household card. */
interface HouseholdCardProps {
  household: MyHouseholdSummary
}

/**
 * The Household card of the Family Profile (script 906): the household the member's family belongs to, read only, for every member. The Head of Household
 * also gets View My Household, which opens the My Household page (feature 313, in the menu only for the head).
 */
export function HouseholdCard({ household }: HouseholdCardProps) {
  //#region Hooks
  const navigate = useNavigate()
  //#endregion

  //#region Render
  return (
    <PrimaryCard
      id="sectionHousehold"
      title={<Row gap={2}><Icon as={Home} />Household</Row>}
      description="The household your family belongs to. Contact the parish office to change it."
      actions={
        <Show when={household.isHead}>
          <Row gap={2} wrap>
            <Badge tone="gold">You Are The Head Of Household</Badge>
            <Button id="btnViewMyHousehold" variant="outline" size="sm" endIcon={<Icon as={ArrowRight} />} onClick={() => { void navigate('/my-household') }}>View My Household</Button>
          </Row>
        </Show>
      }
    >
      <DetailList
        items={[
          { id: 'txtHouseholdName', label: 'Household Name', value: household.name },
          { id: 'txtHouseholdReference', label: 'Household Reference', value: household.code },
          { id: 'txtHeadOfHousehold', label: 'Head Of Household', value: myHouseholdHead(household) },
          { id: 'txtHouseholdAddress', label: 'Address', value: myHouseholdAddress(household) },
          { id: 'txtHouseholdFamilies', label: 'Families', value: familyCountLabel(household.familyCount), note: memberCountLabel(household.memberCount) },
          { id: 'txtHouseholdStatus', label: 'Status', value: <Badge tone={familyProfileStatusTone(household.isActive)} dot>{household.isActive ? 'Active' : 'Inactive'}</Badge> },
          { id: 'txtHouseholdJoinedOn', label: 'Family Joined On', value: formatDate(household.joinedOn) },
        ]}
      />
    </PrimaryCard>
  )
  //#endregion
}
