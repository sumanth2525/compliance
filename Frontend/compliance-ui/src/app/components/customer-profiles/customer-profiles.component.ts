import { Component, OnInit } from '@angular/core';
import { Router } from '@angular/router';
import { ApiService, CustomerProfile } from '../../services/api.service';
import { CommonModule } from '@angular/common';
import { FormsModule } from '@angular/forms';

@Component({
  selector: 'app-customer-profiles',
  standalone: true,
  imports: [CommonModule, FormsModule],
  templateUrl: './customer-profiles.component.html',
  styleUrl: './customer-profiles.component.css'
})
export class CustomerProfilesComponent implements OnInit {
  searchTerm: string = '';
  profiles: CustomerProfile[] = [];
  loading: boolean = false;
  error: string | null = null;

  constructor(
    private apiService: ApiService,
    private router: Router
  ) {}

  ngOnInit(): void {
    this.loadProfiles();
  }

  loadProfiles(): void {
    this.loading = true;
    this.error = null;
    
    this.apiService.searchCustomerProfiles(this.searchTerm || undefined).subscribe({
      next: (data) => {
        this.profiles = data;
        this.loading = false;
      },
      error: (err) => {
        this.error = err.error?.error || 'Failed to load customer profiles';
        this.loading = false;
      }
    });
  }

  onSearch(): void {
    this.loadProfiles();
  }

  viewDetails(customerNumber: string): void {
    this.router.navigate(['/customer-profiles', customerNumber]);
  }

  formatDate(dateString?: string): string {
    if (!dateString) return 'N/A';
    return new Date(dateString).toLocaleString();
  }
}

