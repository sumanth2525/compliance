import { Routes } from '@angular/router';
import { CustomerProfilesComponent } from './components/customer-profiles/customer-profiles.component';
import { CustomerDetailComponent } from './components/customer-detail/customer-detail.component';
import { DatagenComponent } from './components/datagen/datagen.component';

export const routes: Routes = [
  { path: '', redirectTo: '/customer-profiles', pathMatch: 'full' },
  { path: 'customer-profiles', component: CustomerProfilesComponent },
  { path: 'customer-profiles/:customerNumber', component: CustomerDetailComponent },
  { path: 'datagen', component: DatagenComponent }
];
