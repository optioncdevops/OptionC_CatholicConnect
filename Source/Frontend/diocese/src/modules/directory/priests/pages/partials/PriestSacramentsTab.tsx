import type { Control } from 'react-hook-form'
import { FormGrid, FormSection, FormTextField } from '@app/components/formControls'
import { Stack } from '@app/components/layout'
import { todayIsoDate } from '@app/utilities/dateFormat'
import type { PriestFormValues } from '../../types/Priest.types'
import { PRIEST_FIELD_LIMITS } from '../../validators/Priest.validator'

export interface PriestSacramentsTabProps {
  control: Control<PriestFormValues>
}

/** The Sacraments tab of the pastor form: baptism, holy eucharist, confirmation, holy orders and the anointing of the sick. Every value is optional; a date is not in the future and follows the one before. */
export function PriestSacramentsTab({ control }: PriestSacramentsTabProps) {
  const today = todayIsoDate()
  return (
    <Stack gap={5}>
      <FormSection level="secondary" id="sectionBaptism" title="Baptism">
        <FormGrid>
          <FormTextField id="dtpBaptismDate" control={control} name="sacrament.baptismDate" label="Date of Baptism" type="date" explainYearRange placeholder="Select date of baptism" max={today} />
          <FormTextField id="txtBaptismGodFather" control={control} name="sacrament.baptismGodFather" label="Name of Godfather" placeholder="Enter name of godfather" maxLength={PRIEST_FIELD_LIMITS.sacramentPerson} />
          <FormTextField id="txtBaptismGodMother" control={control} name="sacrament.baptismGodMother" label="Name of Godmother" placeholder="Enter name of godmother" maxLength={PRIEST_FIELD_LIMITS.sacramentPerson} />
          <FormTextField id="txtBaptismParish" control={control} name="sacrament.baptismParish" label="Name of Parish" placeholder="Enter name of parish" maxLength={PRIEST_FIELD_LIMITS.sacramentText} />
          <FormTextField id="txtBaptismPastor" control={control} name="sacrament.baptismPastor" label="Name of The Pastor" placeholder="Enter name of the pastor" maxLength={PRIEST_FIELD_LIMITS.sacramentPerson} />
          <FormTextField id="txtBaptismPlace" control={control} name="sacrament.baptismPlace" label="Name of The Place" placeholder="Enter name of the place" maxLength={PRIEST_FIELD_LIMITS.sacramentText} />
        </FormGrid>
      </FormSection>
      <FormSection level="secondary" id="sectionEucharist" title="Holy Eucharist">
        <FormGrid cols={4}>
          <FormTextField id="dtpEucharistDate" control={control} name="sacrament.eucharistDate" label="Date of Holy Eucharist" type="date" explainYearRange placeholder="Select date of holy eucharist" max={today} />
          <FormTextField id="txtEucharistParish" control={control} name="sacrament.eucharistParish" label="Name of Parish" placeholder="Enter name of parish" maxLength={PRIEST_FIELD_LIMITS.sacramentText} />
          <FormTextField id="txtEucharistPastor" control={control} name="sacrament.eucharistPastor" label="Name of The Pastor" placeholder="Enter name of the pastor" maxLength={PRIEST_FIELD_LIMITS.sacramentPerson} />
          <FormTextField id="txtEucharistPlace" control={control} name="sacrament.eucharistPlace" label="Name of The Place" placeholder="Enter name of the place" maxLength={PRIEST_FIELD_LIMITS.sacramentText} />
        </FormGrid>
      </FormSection>
      <FormSection level="secondary" id="sectionConfirmation" title="Confirmation">
        <FormGrid cols={4}>
          <FormTextField id="dtpConfirmationDate" control={control} name="sacrament.confirmationDate" label="Date of Confirmation" type="date" explainYearRange placeholder="Select date of confirmation" max={today} />
          <FormTextField id="txtConfirmationParish" control={control} name="sacrament.confirmationParish" label="Name of Parish" placeholder="Enter name of parish" maxLength={PRIEST_FIELD_LIMITS.sacramentText} />
          <FormTextField id="txtConfirmationPastor" control={control} name="sacrament.confirmationPastor" label="Name of The Pastor" placeholder="Enter name of the pastor" maxLength={PRIEST_FIELD_LIMITS.sacramentPerson} />
          <FormTextField id="txtConfirmationPlace" control={control} name="sacrament.confirmationPlace" label="Name of The Place" placeholder="Enter name of the place" maxLength={PRIEST_FIELD_LIMITS.sacramentText} />
        </FormGrid>
      </FormSection>
      <FormSection level="secondary" id="sectionHolyOrders" title="Holy Orders">
        <FormGrid cols={4}>
          <FormTextField id="dtpOrdinationDate" control={control} name="sacrament.ordinationDate" label="Date of Ordination" type="date" explainYearRange placeholder="Select date of ordination" max={today} />
          <FormTextField id="txtOrdinationParish" control={control} name="sacrament.ordinationParish" label="Name of Parish" placeholder="Enter name of parish" maxLength={PRIEST_FIELD_LIMITS.sacramentText} />
          <FormTextField id="txtOrdinationBishop" control={control} name="sacrament.ordinationBishop" label="Name of The Bishop" placeholder="Enter name of the bishop" maxLength={PRIEST_FIELD_LIMITS.sacramentPerson} />
          <FormTextField id="txtOrdinationPlace" control={control} name="sacrament.ordinationPlace" label="Name of The Place" placeholder="Enter name of the place" maxLength={PRIEST_FIELD_LIMITS.sacramentText} />
        </FormGrid>
      </FormSection>
      <FormSection level="secondary" id="sectionAnointing" title="Anointing of The Sick">
        <FormGrid>
          <FormTextField id="dtpAnointingDate" control={control} name="sacrament.anointingDate" label="Date of Anointing" type="date" explainYearRange placeholder="Select date of anointing" max={today} />
          <FormTextField id="txtAnointingParish" control={control} name="sacrament.anointingParish" label="Name of Parish" placeholder="Enter name of parish" maxLength={PRIEST_FIELD_LIMITS.sacramentText} />
          <FormTextField id="txtAnointingPastor" control={control} name="sacrament.anointingPastor" label="Name of The Pastor" placeholder="Enter name of the pastor" maxLength={PRIEST_FIELD_LIMITS.sacramentPerson} />
          <FormTextField id="txtAnointingPlace" control={control} name="sacrament.anointingPlace" label="Name of The Place" placeholder="Enter name of the place" maxLength={PRIEST_FIELD_LIMITS.anointingPlace} />
        </FormGrid>
      </FormSection>
      <FormSection level="secondary" id="sectionBurial" title="Burial">
        <FormGrid>
          <FormTextField id="txtBurialPlace" control={control} name="sacrament.burialPlace" label="Place of Burial" placeholder="Enter place of burial" maxLength={PRIEST_FIELD_LIMITS.sacramentText} />
          <FormTextField id="txtBurialRites" control={control} name="sacrament.burialRites" label="Buried With the Rites Of" placeholder="Enter rites of the burial" maxLength={PRIEST_FIELD_LIMITS.sacramentText} />
        </FormGrid>
      </FormSection>
    </Stack>
  )
}
